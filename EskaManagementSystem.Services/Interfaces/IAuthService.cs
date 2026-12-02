using EskaManagementSystem.Entities.DTOs.Auth;

namespace EskaManagementSystem.Services.Interfaces;

using EskaManagementSystem.Entities.DTOs.Password;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
    Task<bool> ChangePasswordAsync(ChangePasswordRequestDto request);
}