namespace Application.DTOs;

public class ChatGroupDto
{
    public Guid Id { get; set; }
    public string GroupName { get; set; }
    public string Description { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByUsername { get; set; }
    public List<Guid> MemberIds { get; set; } = new List<Guid>();
}