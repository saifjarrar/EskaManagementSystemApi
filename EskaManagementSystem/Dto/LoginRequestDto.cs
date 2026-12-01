using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.DTOs.Auth;

public class LoginRequestDto
{
    [Required]
    [StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Password { get; set; } = string.Empty;
}