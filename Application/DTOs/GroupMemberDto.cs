namespace Application.DTOs;

public class GroupMemberDto
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; }
}