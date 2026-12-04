using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.Password;

public class ChangePasswordRequestDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(20)]
    public string NewPassword { get; set; } = string.Empty;
}