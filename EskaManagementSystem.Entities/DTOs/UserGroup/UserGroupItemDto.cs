namespace EskaManagementSystem.Entities.DTOs.UserGroup;

public class UserGroupItemDto
{
    public int GroupId { get; set; }

    public string GroupName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public int CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
}
