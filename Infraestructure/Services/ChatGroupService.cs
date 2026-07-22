using Application.DTOs;
using Application.Interfaces;
using Infraestructure.Data;
using Infraestructure.Models;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Services;

public class ChatGroupService : IChatGroupService
{
    private readonly DuxContext _context;

    public ChatGroupService(DuxContext context) => _context = context;

    public async Task<ChatGroupDto> CreateGroup(ChatGroupDto groupDto, Guid creatorId)
    {
        // Validar que haya al menos 2 miembros adicionales (mínimo 3 contando al creador)
        var allMembers = new List<Guid> { creatorId };
        if (groupDto.MemberIds != null)
        {
            allMembers.AddRange(groupDto.MemberIds);
        }

        // Eliminar duplicados
        allMembers = allMembers.Distinct().ToList();

        if (allMembers.Count < 3)
        {
            throw new Exception("Un grupo debe tener al menos 3 miembros (incluyendo al creador)");
        }

        // Verificar que todos los miembros existan
        var existingUsers = await _context.Users
            .Where(u => allMembers.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();

        var missingUsers = allMembers.Except(existingUsers).ToList();
        if (missingUsers.Any())
        {
            throw new Exception($"Los siguientes usuarios no existen: {string.Join(", ", missingUsers)}");
        }

        var group = new ChatGroup
        {
            GroupName = groupDto.GroupName,
            Description = groupDto.Description,
            CreatedBy = creatorId,
            CreatedAt = DateTime.UtcNow
        };

        _context.ChatGroups.Add(group);
        await _context.SaveChangesAsync();

        // Agregar miembros al grupo
        foreach (var memberId in allMembers)
        {
            var member = new GroupMember
            {
                GroupId = group.Id,
                UserId = memberId,
                JoinedAt = DateTime.UtcNow
            };
            _context.GroupMembers.Add(member);
        }

        await _context.SaveChangesAsync();

        var creator = await _context.Users.FindAsync(creatorId);
        return new ChatGroupDto
        {
            Id = group.Id,
            GroupName = group.GroupName,
            Description = group.Description,
            CreatedBy = group.CreatedBy,
            CreatedByUsername = creator.Username
        };
    }

    public async Task<ChatGroupDto> UpdateGroup(ChatGroupDto groupDto)
    {
        var group = await _context.ChatGroups.FindAsync(groupDto.Id);
        if (group == null) throw new Exception("Group not found");

        group.GroupName = groupDto.GroupName;
        group.Description = groupDto.Description;

        await _context.SaveChangesAsync();

        var creator = await _context.Users.FindAsync(group.CreatedBy);
        return new ChatGroupDto
        {
            Id = group.Id,
            GroupName = group.GroupName,
            Description = group.Description,
            CreatedBy = group.CreatedBy,
            CreatedByUsername = creator.Username
        };
    }

    public async Task<bool> DeleteGroup(Guid groupId)
    {
        var group = await _context.ChatGroups.FindAsync(groupId);
        if (group == null) return false;

        _context.ChatGroups.Remove(group);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ChatGroupDto> GetGroupById(Guid groupId)
    {
        var group = await _context.ChatGroups
            .Include(g => g.CreatedByNavigation)
            .FirstOrDefaultAsync(g => g.Id == groupId);

        if (group == null) throw new Exception("Group not found");

        return new ChatGroupDto
        {
            Id = group.Id,
            GroupName = group.GroupName,
            Description = group.Description,
            CreatedBy = group.CreatedBy,
            CreatedByUsername = group.CreatedByNavigation?.Username ?? "Unknown"
        };
    }

    public async Task<List<ChatGroupDto>> GetUserGroups(Guid userId)
    {
        var groups = await _context.GroupMembers
            .Where(gm => gm.UserId == userId)
            .Include(gm => gm.Group)
            .ThenInclude(g => g.CreatedByNavigation)
            .Select(gm => new ChatGroupDto
            {
                Id = gm.Group.Id,
                GroupName = gm.Group.GroupName,
                Description = gm.Group.Description,
                CreatedBy = gm.Group.CreatedBy,
                CreatedByUsername = gm.Group.CreatedByNavigation.Username
            })
            .Distinct()
            .ToListAsync();

        return groups;
    }

    public async Task<bool> AddUserToGroup(Guid groupId, Guid userId)
    {
        // Verificar si el usuario ya es miembro
        var existing = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);

        if (existing != null) return false;

        // Verificar que el usuario exista
        var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
        if (!userExists) return false;

        var member = new GroupMember
        {
            GroupId = groupId,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        };

        _context.GroupMembers.Add(member);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveUserFromGroup(Guid groupId, Guid userId)
    {
        var member = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);

        if (member == null) return false;

        _context.GroupMembers.Remove(member);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<GroupMemberDto>> GetGroupMembers(Guid groupId)
    {
        var members = await _context.GroupMembers
            .Where(gm => gm.GroupId == groupId)
            .Include(gm => gm.User)
            .Select(gm => new GroupMemberDto
            {
                GroupId = gm.GroupId,
                UserId = gm.UserId,
                Username = gm.User.Username
            })
            .ToListAsync();

        return members;
    }

    public async Task<bool> IsUserInGroup(Guid groupId, Guid userId)
    {
        return await _context.GroupMembers
            .AnyAsync(gm => gm.GroupId == groupId && gm.UserId == userId);
    }

    public async Task<List<ChatGroupDto>> GetAllGroups()
    {
        var groups = await _context.ChatGroups
            .Include(g => g.CreatedByNavigation)
            .Select(g => new ChatGroupDto
            {
                Id = g.Id,
                GroupName = g.GroupName,
                Description = g.Description,
                CreatedBy = g.CreatedBy,
                CreatedByUsername = g.CreatedByNavigation.Username
            })
            .ToListAsync();

        return groups;
    }

    public async Task<Guid?> GetOrCreateGlobalGroup()
    {
        var globalGroup = await _context.ChatGroups
            .FirstOrDefaultAsync(g => g.GroupName == "Global" || g.GroupName == "General");

        if (globalGroup == null)
        {
            // Crear grupo global
            var admin = await _context.Users.FirstOrDefaultAsync(u => u.Username == "admin");
            if (admin == null)
            {
                admin = await _context.Users.FirstOrDefaultAsync();
                if (admin == null) return null;
            }

            globalGroup = new ChatGroup
            {
                GroupName = "Global",
                Description = "Chat global para todos los usuarios",
                CreatedBy = admin.Id,
                CreatedAt = DateTime.UtcNow
            };

            _context.ChatGroups.Add(globalGroup);
            await _context.SaveChangesAsync();

            // Agregar a todos los usuarios activos al grupo global
            var activeUsers = await _context.Users
                .Where(u => u.IsActive == true)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var userId in activeUsers)
            {
                var member = new GroupMember
                {
                    GroupId = globalGroup.Id,
                    UserId = userId,
                    JoinedAt = DateTime.UtcNow
                };
                _context.GroupMembers.Add(member);
            }

            await _context.SaveChangesAsync();
        }

        return globalGroup.Id;
    }
}