using EskaManagementSystem.Entities.DTOs.Auth;

namespace EskaManagementSystem.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
}