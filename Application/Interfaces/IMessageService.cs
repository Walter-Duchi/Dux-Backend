using Application.DTOs;

namespace Application.Interfaces;

public interface IMessageService
{
    Task<MessageDto> SendPrivateMessage(MessageDto messageDto);
    Task<MessageDto> SendGroupMessage(MessageDto messageDto);
    Task<List<MessageDto>> GetPrivateMessages(Guid userId1, Guid userId2);
    Task<List<MessageDto>> GetGroupMessages(Guid groupId);
    Task<bool> DeleteMessage(Guid messageId);
}