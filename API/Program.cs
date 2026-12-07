using Application.DTOs;
using Application.Interfaces;
using Infraestructure;
using Infrastructure.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la connection string");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins(
            "https://dux-nine.vercel.app",     // tu frontend
            "http://dux-nine.vercel.app",
            "https://dux.runasp.net",           // tu backend
            "http://dux.runasp.net"
        )
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();   // Necesario para SignalR y cookies
    });
});

// Configurar JWT
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = context =>
        {
            if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
            {
                context.Response.Headers.Add("Token-Expired", "true");
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseCors("AllowAll");

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Chat API V1");
    c.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();

// Mapear SignalR hub
app.MapHub<ChatHub>("/chatHub");

// Crear grupo global al iniciar si no existe
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var groupService = services.GetRequiredService<IChatGroupService>();
        var chatGroupService = groupService as Infrastructure.Services.ChatGroupService;
        if (chatGroupService != null)
        {
            var globalGroupId = await chatGroupService.GetOrCreateGlobalGroup();
            Console.WriteLine($"Global group ID: {globalGroupId}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error creating global group: {ex.Message}");
    }
}

// Endpoints API
app.MapPost("/api/auth/register", async (UserRegisterDto registerDto, IUserService userService) =>
{
    try
    {
        var user = await userService.RegisterUser(registerDto);
        var token = GenerateJwtToken(user, jwtKey, jwtIssuer, jwtAudience);
        return Results.Ok(new { user, token });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.MapPost("/api/auth/login", async (UserLoginDto loginDto, IUserService userService) =>
{
    try
    {
        var user = await userService.LoginUser(loginDto);
        var token = GenerateJwtToken(user, jwtKey, jwtIssuer, jwtAudience);
        return Results.Ok(new { user, token });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.MapGet("/api/auth/validate", async (HttpContext context, IUserService userService) =>
{
    var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out var id))
        return Results.Unauthorized();

    try
    {
        var user = await userService.GetUserById(id);
        return Results.Ok(new { user.Id, user.Username, user.Email });
    }
    catch
    {
        return Results.Unauthorized();
    }
}).RequireAuthorization();

app.MapGet("/api/users", async (IUserService userService, HttpContext context) =>
{
    var currentUserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var users = await userService.GetAllUsers();
    // Filtrar usuario actual
    users = users.Where(u => u.Id.ToString() != currentUserId).ToList();
    return Results.Ok(users);
}).RequireAuthorization();

app.MapGet("/api/users/{userId}", async (Guid userId, IUserService userService) =>
{
    try
    {
        var user = await userService.GetUserById(userId);
        return Results.Ok(user);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapPost("/api/messages/private", async (MessageDto messageDto, IMessageService messageService, IHubContext<ChatHub> hubContext) =>
{
    try
    {
        var message = await messageService.SendPrivateMessage(messageDto);

        // Enviar a ambos usuarios usando SignalR
        await hubContext.Clients.User(message.SenderId.ToString())
            .SendAsync("ReceivePrivateMessage", message.SenderId, message.SenderUsername, message.Content, message.CreatedAt);

        await hubContext.Clients.User(message.ReceiverId.Value.ToString())
            .SendAsync("ReceivePrivateMessage", message.SenderId, message.SenderUsername, message.Content, message.CreatedAt);

        return Results.Ok(message);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapGet("/api/messages/private/{userId1}/{userId2}", async (Guid userId1, Guid userId2, IMessageService messageService) =>
{
    var messages = await messageService.GetPrivateMessages(userId1, userId2);
    return Results.Ok(messages);
}).RequireAuthorization();

app.MapPost("/api/messages/group", async (MessageDto messageDto, IMessageService messageService, IHubContext<ChatHub> hubContext) =>
{
    try
    {
        var message = await messageService.SendGroupMessage(messageDto);
        await hubContext.Clients.Group($"group_{message.GroupId}")
            .SendAsync("ReceiveGroupMessage", message.SenderId, message.SenderUsername, message.Content, message.CreatedAt);
        return Results.Ok(message);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapPost("/api/messages/global", async (MessageDto messageDto, IMessageService messageService, IHubContext<ChatHub> hubContext) =>
{
    try
    {
        // Buscar el grupo global
        var groupService = app.Services.CreateScope().ServiceProvider.GetRequiredService<IChatGroupService>();
        var chatGroupService = groupService as Infrastructure.Services.ChatGroupService;
        var globalGroupId = await chatGroupService.GetOrCreateGlobalGroup();

        if (!globalGroupId.HasValue)
        {
            return Results.BadRequest(new { message = "Global group not found" });
        }

        messageDto.GroupId = globalGroupId.Value;
        var message = await messageService.SendGroupMessage(messageDto);

        await hubContext.Clients.Group("global_group")
            .SendAsync("ReceiveGlobalMessage", message.SenderId, message.SenderUsername, message.Content, message.CreatedAt);

        return Results.Ok(message);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapGet("/api/messages/group/{groupId}", async (Guid groupId, IMessageService messageService) =>
{
    var messages = await messageService.GetGroupMessages(groupId);
    return Results.Ok(messages);
}).RequireAuthorization();

app.MapPost("/api/groups", async (ChatGroupDto groupDto, IChatGroupService groupService, HttpContext context) =>
{
    try
    {
        var userId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new Exception("User not authenticated"));

        // Si no hay miembros seleccionados, crear solo el usuario actual como miembro
        if (groupDto.MemberIds == null || groupDto.MemberIds.Count == 0)
        {
            groupDto.MemberIds = new List<Guid> { userId };
        }
        else
        {
            // Asegurarse de que el creador esté incluido
            if (!groupDto.MemberIds.Contains(userId))
            {
                groupDto.MemberIds.Add(userId);
            }
        }

        var group = await groupService.CreateGroup(groupDto, userId);
        return Results.Ok(group);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapGet("/api/groups/user/{userId}", async (Guid userId, IChatGroupService groupService) =>
{
    var groups = await groupService.GetUserGroups(userId);
    return Results.Ok(groups);
}).RequireAuthorization();

app.MapGet("/api/groups", async (IChatGroupService groupService) =>
{
    var groups = await (groupService as Infrastructure.Services.ChatGroupService).GetAllGroups();
    return Results.Ok(groups);
}).RequireAuthorization();

app.MapGet("/api/groups/{groupId}", async (Guid groupId, IChatGroupService groupService) =>
{
    try
    {
        var group = await groupService.GetGroupById(groupId);
        return Results.Ok(group);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapPost("/api/groups/{groupId}/add-user/{userId}", async (Guid groupId, Guid userId, IChatGroupService groupService, IHubContext<ChatHub> hubContext) =>
{
    try
    {
        var result = await groupService.AddUserToGroup(groupId, userId);
        if (result)
        {
            // Agregar usuario al grupo de SignalR
            await hubContext.Groups.AddToGroupAsync(userId.ToString(), $"group_{groupId}");
        }
        return Results.Ok(new { success = result });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
}).RequireAuthorization();

app.MapGet("/api/groups/{groupId}/members", async (Guid groupId, IChatGroupService groupService) =>
{
    var members = await groupService.GetGroupMembers(groupId);
    return Results.Ok(members);
}).RequireAuthorization();

app.MapGet("/api/groups/global/id", async (IChatGroupService groupService) =>
{
    var chatGroupService = groupService as Infrastructure.Services.ChatGroupService;
    var globalGroupId = await chatGroupService.GetOrCreateGlobalGroup();
    return Results.Ok(new { globalGroupId });
}).RequireAuthorization();

app.Run();

string GenerateJwtToken(UserDto user, string key, string issuer, string audience)
{
    var tokenHandler = new JwtSecurityTokenHandler();
    var tokenKey = Encoding.UTF8.GetBytes(key);

    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email)
        }),
        Expires = DateTime.UtcNow.AddDays(7),
        Issuer = issuer,
        Audience = audience,
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(tokenKey),
            SecurityAlgorithms.HmacSha256Signature)
    };

    var token = tokenHandler.CreateToken(tokenDescriptor);
    return tokenHandler.WriteToken(token);
}