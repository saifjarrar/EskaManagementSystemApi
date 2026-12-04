using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.User;

public class CreateUserRequestDto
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

    [Required]
    [MinLength(8)]
    [MaxLength(20)]
    public string Password { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }

    public bool SystemUser { get; set; }

    [Range(1, int.MaxValue)]
    public int? CompanyId { get; set; }
}
