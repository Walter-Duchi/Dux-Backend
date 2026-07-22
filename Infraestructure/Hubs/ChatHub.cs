using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace Infrastructure.Hubs;

public class ChatHub : Hub
{
    private static readonly Dictionary<string, string> _userConnections = new();

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            // Agregar conexión al usuario
            _userConnections[Context.ConnectionId] = userId;

            // Agregar a grupo personal usando User
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");

            Console.WriteLine($"User {userId} connected with connection ID: {Context.ConnectionId}");

            // Notificar a otros usuarios
            await Clients.Group("global_group").SendAsync("UserConnected", userId);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            // Remover conexión
            _userConnections.Remove(Context.ConnectionId);

            // Remover de grupo personal
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");

            Console.WriteLine($"User {userId} disconnected.");

            // Notificar a otros usuarios
            await Clients.Group("global_group").SendAsync("UserDisconnected", userId);
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendPrivateMessage(Guid receiverId, string content)
    {
        var senderId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrEmpty(senderId) || string.IsNullOrEmpty(senderUsername))
        {
            throw new HubException("User not found.");
        }

        // Enviar al receptor
        await Clients.Group($"user_{receiverId}").SendAsync("ReceivePrivateMessage",
            Guid.Parse(senderId), senderUsername, content, DateTime.UtcNow);

        // También enviar al remitente (para que vea su mensaje)
        await Clients.Group($"user_{senderId}").SendAsync("ReceivePrivateMessage",
            Guid.Parse(senderId), senderUsername, content, DateTime.UtcNow);
    }

    public async Task SendGroupMessage(Guid groupId, string content)
    {
        var senderId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrEmpty(senderId) || string.IsNullOrEmpty(senderUsername))
        {
            throw new HubException("User not found.");
        }

        await Clients.Group($"group_{groupId}").SendAsync("ReceiveGroupMessage",
            Guid.Parse(senderId), senderUsername, content, DateTime.UtcNow);
    }

    public async Task JoinGroup(string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        Console.WriteLine($"User joined group {groupName}");
    }

    public async Task LeaveGroup(string groupName)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        Console.WriteLine($"User left group {groupName}");
    }

    public async Task SendGlobalMessage(string content)
    {
        var senderId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrEmpty(senderId) || string.IsNullOrEmpty(senderUsername))
        {
            throw new HubException("User not found.");
        }

        await Clients.Group("global_group").SendAsync("ReceiveGlobalMessage",
            Guid.Parse(senderId), senderUsername, content, DateTime.UtcNow);
    }
}