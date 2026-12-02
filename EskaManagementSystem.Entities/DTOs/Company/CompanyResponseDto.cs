
namespace EskaManagementSystem.Entities.DTOs.Company;

public class CompanyResponseDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }
}
