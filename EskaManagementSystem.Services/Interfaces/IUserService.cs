
using EskaManagementSystem.Entities.DTOs.User;

namespace EskaManagementSystem.Services.Interfaces;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(
        CreateUserRequestDto request,
        int? allowedCompanyId = null);

    Task<List<UserResponseDto>> GetUsersAsync(
        string? search,
        int? companyId,
        int? allowedCompanyId = null);

    Task<UserResponseDto?> GetUserByIdAsync(
        int id,
        int? allowedCompanyId = null);

    Task<UserResponseDto?> UpdateMyProfileAsync(
        int userId,
        UpdateMyProfileRequestDto request);

    Task<UserResponseDto?> UpdateUserAsync(
        int id,
        UpdateUserRequestDto request,
        int? allowedCompanyId = null);

    Task<bool> DeleteUserAsync(
        int id,
        int? allowedCompanyId = null);
}
