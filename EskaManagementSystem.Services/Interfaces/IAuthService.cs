using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Entities.DTOs.Password;

namespace EskaManagementSystem.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
    Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequestDto request);
}
