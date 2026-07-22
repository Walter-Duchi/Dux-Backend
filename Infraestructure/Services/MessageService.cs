using Application.DTOs;
using Application.Interfaces;
using Infraestructure.Data;
using Infraestructure.Models;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Services;

public class MessageService : IMessageService
{
    private readonly DuxContext _context;

    public MessageService(DuxContext context) => _context = context;

    public async Task<MessageDto> SendPrivateMessage(MessageDto messageDto)
    {
        // Verificar que el receptor exista
        var receiver = await _context.Users.FindAsync(messageDto.ReceiverId);
        if (receiver == null)
        {
            throw new Exception("Receiver not found");
        }

        var message = new PrivateMessage
        {
            SenderId = messageDto.SenderId,
            ReceiverId = messageDto.ReceiverId.Value,
            Content = messageDto.Content,
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        };

        _context.PrivateMessages.Add(message);
        await _context.SaveChangesAsync();

        var sender = await _context.Users.FindAsync(messageDto.SenderId);

        return new MessageDto
        {
            Id = message.Id,
            SenderId = message.SenderId,
            ReceiverId = message.ReceiverId,
            Content = message.Content,
            CreatedAt = message.CreatedAt ?? DateTime.UtcNow,
            SenderUsername = sender.Username,
            ReceiverUsername = receiver.Username
        };
    }

    public async Task<MessageDto> SendGroupMessage(MessageDto messageDto)
    {
        // Verificar que el grupo exista y que el usuario sea miembro
        var group = await _context.ChatGroups.FindAsync(messageDto.GroupId);
        if (group == null)
        {
            throw new Exception("Group not found");
        }

        var isMember = await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == messageDto.GroupId && gm.UserId == messageDto.SenderId);

        if (!isMember)
        {
            throw new Exception("User is not a member of this group");
        }

        var message = new GroupMessage
        {
            GroupId = messageDto.GroupId.Value,
            SenderId = messageDto.SenderId,
            Content = messageDto.Content,
            CreatedAt = DateTime.UtcNow
        };

        _context.GroupMessages.Add(message);
        await _context.SaveChangesAsync();

        var sender = await _context.Users.FindAsync(messageDto.SenderId);

        return new MessageDto
        {
            Id = message.Id,
            SenderId = message.SenderId,
            GroupId = message.GroupId,
            Content = message.Content,
            CreatedAt = message.CreatedAt ?? DateTime.UtcNow,
            SenderUsername = sender.Username,
            GroupName = group.GroupName
        };
    }

    public async Task<List<MessageDto>> GetPrivateMessages(Guid userId1, Guid userId2)
    {
        var messages = await _context.PrivateMessages
            .Where(m => (m.SenderId == userId1 && m.ReceiverId == userId2) ||
                       (m.SenderId == userId2 && m.ReceiverId == userId1))
            .OrderBy(m => m.CreatedAt)
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .ToListAsync();

        var result = new List<MessageDto>();
        foreach (var message in messages)
        {
            result.Add(new MessageDto
            {
                Id = message.Id,
                SenderId = message.SenderId,
                ReceiverId = message.ReceiverId,
                Content = message.Content,
                CreatedAt = message.CreatedAt ?? DateTime.UtcNow,
                SenderUsername = message.Sender?.Username ?? "Unknown",
                ReceiverUsername = message.Receiver?.Username ?? "Unknown"
            });
        }
        return result;
    }

    public async Task<List<MessageDto>> GetGroupMessages(Guid groupId)
    {
        var messages = await _context.GroupMessages
            .Where(m => m.GroupId == groupId)
            .OrderBy(m => m.CreatedAt)
            .Include(m => m.Sender)
            .Include(m => m.Group)
            .ToListAsync();

        var result = new List<MessageDto>();
        foreach (var message in messages)
        {
            result.Add(new MessageDto
            {
                Id = message.Id,
                SenderId = message.SenderId,
                GroupId = message.GroupId,
                Content = message.Content,
                CreatedAt = message.CreatedAt ?? DateTime.UtcNow,
                SenderUsername = message.Sender?.Username ?? "Unknown",
                GroupName = message.Group?.GroupName ?? "Unknown"
            });
        }
        return result;
    }

    public async Task<bool> DeleteMessage(Guid messageId)
    {
        var privateMessage = await _context.PrivateMessages.FindAsync(messageId);
        if (privateMessage != null)
        {
            _context.PrivateMessages.Remove(privateMessage);
            await _context.SaveChangesAsync();
            return true;
        }

        var groupMessage = await _context.GroupMessages.FindAsync(messageId);
        if (groupMessage != null)
        {
            _context.GroupMessages.Remove(groupMessage);
            await _context.SaveChangesAsync();
            return true;
        }

        return false;
    }

    public async Task<List<MessageDto>> GetRecentPrivateMessages(Guid userId, int limit = 50)
    {
        var messages = await _context.PrivateMessages
            .Where(m => m.SenderId == userId || m.ReceiverId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(limit)
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .ToListAsync();

        var result = new List<MessageDto>();
        foreach (var message in messages)
        {
            result.Add(new MessageDto
            {
                Id = message.Id,
                SenderId = message.SenderId,
                ReceiverId = message.ReceiverId,
                Content = message.Content,
                CreatedAt = message.CreatedAt ?? DateTime.UtcNow,
                SenderUsername = message.Sender?.Username ?? "Unknown",
                ReceiverUsername = message.Receiver?.Username ?? "Unknown"
            });
        }
        return result.OrderBy(m => m.CreatedAt).ToList();
    }

    public async Task<bool> MarkAsRead(Guid messageId)
    {
        var message = await _context.PrivateMessages.FindAsync(messageId);
        if (message == null) return false;

        message.IsRead = true;
        await _context.SaveChangesAsync();
        return true;
    }
}