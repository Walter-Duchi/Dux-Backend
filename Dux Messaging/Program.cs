using Application.DTOs;
using Application.Interfaces;
using Infraestructure;
using Infrastructure.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("secrets.json", optional: true, reloadOnChange: true);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
    };
});
builder.Services.AddAuthorization();
var app = builder.Build();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapHub<ChatHub>("/chatHub");
app.MapPost("/api/auth/register", async (UserRegisterDto registerDto, IUserService userService) =>
{
    try
    {
        var user = await userService.RegisterUser(registerDto);
        var token = GenerateJwtToken(user);
        return Results.Ok(new { user, token });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
});
app.MapPost("/api/auth/login", async (UserLoginDto loginDto, IUserService userService) =>
{
    try
    {
        var user = await userService.LoginUser(loginDto);
        var token = GenerateJwtToken(user);
        return Results.Ok(new { user, token });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
});
app.MapGet("/api/auth/validate", (HttpContext context) =>
{
    var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var username = context.User.FindFirst(ClaimTypes.Name)?.Value;
    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();
    return Results.Ok(new { userId = Guid.Parse(userId), username });
}).RequireAuthorization();
app.MapPost("/api/auth/reset-request", async (string email, IUserService userService) =>
{
    var result = await userService.ResetPasswordRequest(email);
    return result ? Results.Ok() : Results.BadRequest("Email not found");
});
app.MapPost("/api/auth/reset-password", async (ResetPasswordDto resetDto, IUserService userService) =>
{
    var result = await userService.ResetPassword(resetDto);
    return result ? Results.Ok() : Results.BadRequest("Invalid token or expired");
});
app.MapPost("/api/users/deactivate/{userId}", async (Guid userId, IUserService userService) =>
{
    var result = await userService.DeactivateUser(userId);
    return result ? Results.Ok() : Results.BadRequest("User not found");
}).RequireAuthorization();
app.MapDelete("/api/users/{userId}", async (Guid userId, IUserService userService) =>
{
    var result = await userService.DeleteUser(userId);
    return result ? Results.Ok() : Results.BadRequest("User not found");
}).RequireAuthorization();
app.MapGet("/api/users", async (IUserService userService) =>
{
    var users = await userService.GetAllUsers();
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
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapPost("/api/messages/private", async (MessageDto messageDto, IMessageService messageService, ChatHub chatHub) =>
{
    try
    {
        var message = await messageService.SendPrivateMessage(messageDto);
        await chatHub.SendPrivateMessage(message.ReceiverId.Value, message.SenderUsername, message.Content);
        return Results.Ok(message);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapPost("/api/messages/group", async (MessageDto messageDto, IMessageService messageService, ChatHub chatHub) =>
{
    try
    {
        var message = await messageService.SendGroupMessage(messageDto);
        await chatHub.SendGroupMessage(message.GroupId.Value, message.SenderUsername, message.Content);
        return Results.Ok(message);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapGet("/api/messages/private/{userId1}/{userId2}", async (Guid userId1, Guid userId2, IMessageService messageService) =>
{
    var messages = await messageService.GetPrivateMessages(userId1, userId2);
    return Results.Ok(messages);
}).RequireAuthorization();
app.MapGet("/api/messages/group/{groupId}", async (Guid groupId, IMessageService messageService) =>
{
    var messages = await messageService.GetGroupMessages(groupId);
    return Results.Ok(messages);
}).RequireAuthorization();
app.MapDelete("/api/messages/{messageId}", async (Guid messageId, IMessageService messageService) =>
{
    var result = await messageService.DeleteMessage(messageId);
    return result ? Results.Ok() : Results.BadRequest("Message not found");
}).RequireAuthorization();
app.MapPost("/api/groups", async (ChatGroupDto groupDto, IChatGroupService groupService, HttpContext context) =>
{
    try
    {
        var userId = Guid.Parse(context.User.FindFirst(ClaimTypes.NameIdentifier).Value);
        var group = await groupService.CreateGroup(groupDto, userId);
        return Results.Ok(group);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapPut("/api/groups", async (ChatGroupDto groupDto, IChatGroupService groupService) =>
{
    try
    {
        var group = await groupService.UpdateGroup(groupDto);
        return Results.Ok(group);
    }
    catch (Exception ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapDelete("/api/groups/{groupId}", async (Guid groupId, IChatGroupService groupService) =>
{
    var result = await groupService.DeleteGroup(groupId);
    return result ? Results.Ok() : Results.BadRequest("Group not found");
}).RequireAuthorization();
app.MapGet("/api/groups/user/{userId}", async (Guid userId, IChatGroupService groupService) =>
{
    var groups = await groupService.GetUserGroups(userId);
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
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization();
app.MapPost("/api/groups/{groupId}/members/{userId}", async (Guid groupId, Guid userId, IChatGroupService groupService, ChatHub chatHub) =>
{
    var result = await groupService.AddUserToGroup(groupId, userId);
    if (result) await chatHub.JoinGroup(groupId);
    return result ? Results.Ok() : Results.BadRequest("User already in group");
}).RequireAuthorization();
app.MapDelete("/api/groups/{groupId}/members/{userId}", async (Guid groupId, Guid userId, IChatGroupService groupService, ChatHub chatHub) =>
{
    var result = await groupService.RemoveUserFromGroup(groupId, userId);
    if (result) await chatHub.LeaveGroup(groupId);
    return result ? Results.Ok() : Results.BadRequest("User not in group");
}).RequireAuthorization();
app.MapGet("/api/groups/{groupId}/members", async (Guid groupId, IChatGroupService groupService) =>
{
    var members = await groupService.GetGroupMembers(groupId);
    return Results.Ok(members);
}).RequireAuthorization();
string GenerateJwtToken(UserDto user)
{
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.ASCII.GetBytes(builder.Configuration["Jwt:Key"]);
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email)
        }),
        Expires = DateTime.UtcNow.AddDays(7),
        Issuer = builder.Configuration["Jwt:Issuer"],
        Audience = builder.Configuration["Jwt:Audience"],
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
    };
    var token = tokenHandler.CreateToken(tokenDescriptor);
    return tokenHandler.WriteToken(token);
}
app.Run();