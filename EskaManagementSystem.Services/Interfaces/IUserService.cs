using EskaManagementSystem.Entities.DTOs.User;

namespace EskaManagementSystem.Services.Interfaces;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(
        CreateUserRequestDto request);

    Task<List<UserResponseDto>> GetUsersAsync(
        string? search,
        int? companyId);

    Task<UserResponseDto?> GetUserByIdAsync(int id);

    Task<UserResponseDto?> UpdateUserAsync(
        int id,
        UpdateUserRequestDto request);

    Task<bool> DeleteUserAsync(int id);
}
