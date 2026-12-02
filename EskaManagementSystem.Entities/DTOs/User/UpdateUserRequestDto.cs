using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.User;

public class UpdateUserRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }

    public bool IsAdmin { get; set; }

    public bool SystemUser { get; set; }

    public int? CompanyId { get; set; }
}
