using Application.DTOs;

namespace Application.Interfaces;

public interface IChatGroupService
{
    Task<ChatGroupDto> CreateGroup(ChatGroupDto groupDto, Guid creatorId);
    Task<ChatGroupDto> UpdateGroup(ChatGroupDto groupDto);
    Task<bool> DeleteGroup(Guid groupId);
    Task<ChatGroupDto> GetGroupById(Guid groupId);
    Task<List<ChatGroupDto>> GetUserGroups(Guid userId);
    Task<bool> AddUserToGroup(Guid groupId, Guid userId);
    Task<bool> RemoveUserFromGroup(Guid groupId, Guid userId);
    Task<List<GroupMemberDto>> GetGroupMembers(Guid groupId);
}