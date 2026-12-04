using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.Group;

public class UpdateGroupRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    [Range(1, int.MaxValue)]
    public int CompanyId { get; set; }
}
