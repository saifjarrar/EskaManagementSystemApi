using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.User;

public class UpdateMyProfileRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    public string? PhoneNumber { get; set; }
}
