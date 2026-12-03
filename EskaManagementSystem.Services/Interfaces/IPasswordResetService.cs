using EskaManagementSystem.Entities.DTOs.Auth;

namespace EskaManagementSystem.Services.Interfaces;

public interface IPasswordResetService
{
    Task RequestPasswordResetAsync(ForgotPasswordRequestDto request);

    Task<bool> ResetPasswordAsync(ResetPasswordRequestDto request);
}
