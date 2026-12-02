
using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.Company;

public class UpdateCompanyRequestDto
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(254)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }
}
