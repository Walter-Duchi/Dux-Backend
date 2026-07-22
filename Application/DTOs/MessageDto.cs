namespace Application.DTOs;

public class MessageDto
{
    public Guid Id { get; set; }
    public Guid SenderId { get; set; }
    public Guid? ReceiverId { get; set; }
    public Guid? GroupId { get; set; }
    public string Content { get; set; }
    public DateTime CreatedAt { get; set; }
    public string SenderUsername { get; set; }
    public string? ReceiverUsername { get; set; }
    public string? GroupName { get; set; }
}