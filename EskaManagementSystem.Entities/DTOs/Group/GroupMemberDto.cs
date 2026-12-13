namespace EskaManagementSystem.Entities.DTOs.Group;

public class GroupMemberDto
{
    public int UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
