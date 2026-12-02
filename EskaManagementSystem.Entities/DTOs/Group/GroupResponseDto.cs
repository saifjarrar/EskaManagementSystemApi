namespace EskaManagementSystem.Entities.DTOs.Group;

public class GroupResponseDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
}
