namespace EskaManagementSystem.Entities.DTOs.Report;

public class UserGroupsReportItemDto
{
    public int UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public List<string> GroupNames { get; set; } = [];
}
