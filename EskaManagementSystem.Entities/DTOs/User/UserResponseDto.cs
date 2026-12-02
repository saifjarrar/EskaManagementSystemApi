namespace EskaManagementSystem.Entities.DTOs.User;

public class UserResponseDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }

    public bool IsAdmin { get; set; }

    public bool SystemUser { get; set; }

    public int? CompanyId { get; set; }

    public string? CompanyName { get; set; }
}
