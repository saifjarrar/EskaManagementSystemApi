
using EskaManagementSystem.Entities.DTOs.Group;

namespace EskaManagementSystem.Services.Interfaces;

public interface IGroupService
{
    Task<GroupResponseDto> CreateGroupAsync(
        CreateGroupRequestDto request,
        int? allowedCompanyId = null);

    Task<List<GroupResponseDto>> GetGroupsAsync(
        string? search,
        int? companyId,
        int? allowedCompanyId = null);

    Task<List<GroupMemberDto>> GetGroupMembersAsync(
        int id,
        int? allowedCompanyId = null);

    Task<GroupResponseDto?> GetGroupByIdAsync(
        int id,
        int? allowedCompanyId = null);

    Task<GroupResponseDto?> UpdateGroupAsync(
        int id,
        UpdateGroupRequestDto request,
        int? allowedCompanyId = null);

    Task<bool> DeleteGroupAsync(
        int id,
        int? allowedCompanyId = null);
}
