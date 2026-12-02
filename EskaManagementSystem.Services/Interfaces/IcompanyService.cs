
using EskaManagementSystem.Entities.DTOs.Company;

namespace EskaManagementSystem.Services.Interfaces;

public interface ICompanyService
{
    Task<CompanyResponseDto> CreateCompanyAsync(
        CreateCompanyRequestDto request);

    Task<List<CompanyResponseDto>> GetCompaniesAsync(
        string? search);

    Task<CompanyResponseDto?> GetCompanyByIdAsync(
        int id);

    Task<CompanyResponseDto?> UpdateCompanyAsync(
        int id,
        UpdateCompanyRequestDto request);

    Task<bool> DeleteCompanyAsync(int id);
}
