using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.Group;

public class CreateGroupRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CompanyId { get; set; }
}
