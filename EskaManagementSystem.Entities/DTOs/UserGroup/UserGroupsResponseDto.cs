namespace EskaManagementSystem.Entities.DTOs.UserGroup;

public class UserGroupsResponseDto
{
    public int UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int? CompanyId { get; set; }

    public string? CompanyName { get; set; }

    public List<UserGroupItemDto> Groups { get; set; } = [];
}
