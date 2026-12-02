using EskaManagementSystem.Entities.DTOs.Group;

namespace EskaManagementSystem.Services.Interfaces;

public interface IGroupService
{
    Task<GroupResponseDto> CreateGroupAsync(
        CreateGroupRequestDto request);

    Task<List<GroupResponseDto>> GetGroupsAsync(
        string? search,
        int? companyId);

    Task<GroupResponseDto?> GetGroupByIdAsync(int id);

    Task<GroupResponseDto?> UpdateGroupAsync(
        int id,
        UpdateGroupRequestDto request);

    Task<bool> DeleteGroupAsync(int id);
}
