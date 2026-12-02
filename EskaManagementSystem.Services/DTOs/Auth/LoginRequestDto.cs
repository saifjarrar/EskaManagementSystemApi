using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.DTOs.Auth;

public class LoginRequestDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Password { get; set; } = string.Empty;
}