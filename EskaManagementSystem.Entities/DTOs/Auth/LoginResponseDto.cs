namespace EskaManagementSystem.Entities.DTOs.Auth;

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime TokenExpiration { get; set; }

    public bool RequiresPasswordChange { get; set; }
}