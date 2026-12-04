
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Company;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Services;

public class CompanyService : ICompanyService
{
    private readonly AppDBContext _context;

    public CompanyService(AppDBContext context)
    {
        _context = context;
    }

    public async Task<CompanyResponseDto> CreateCompanyAsync(
        CreateCompanyRequestDto request)
    {
        var companyName = request.Name.Trim();
        if (await _context.Companies.AnyAsync(company =>
            company.Name == companyName))
        {
            throw new InvalidOperationException(
                "A company with this name already exists.");
        }

        var company = new Company
        {
            Name = companyName,
            Email = request.Email?.Trim() ?? string.Empty,
            PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
            IsActive = true
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        return MapToResponse(company);
    }

    public async Task<List<CompanyResponseDto>> GetCompaniesAsync(
        string? search)
    {
        var query = _context.Companies
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(company =>
                company.Name.Contains(searchTerm));
        }

        var companies = await query
            .OrderBy(company => company.Name)
            .ToListAsync();

        return companies.Select(MapToResponse).ToList();
    }

    public async Task<CompanyResponseDto?> GetCompanyByIdAsync(
        int id)
    {
        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(company => company.Id == id);

        return company is null ? null : MapToResponse(company);
    }

    public async Task<CompanyResponseDto?> UpdateCompanyAsync(
        int id,
        UpdateCompanyRequestDto request)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(company => company.Id == id);

        if (company is null)
        {
            return null;
        }

        var companyName = request.Name.Trim();
        if (await _context.Companies.AnyAsync(existingCompany =>
            existingCompany.Id != id &&
            existingCompany.Name == companyName))
        {
            throw new InvalidOperationException(
                "A company with this name already exists.");
        }

        company.Name = companyName;
        company.Email = request.Email?.Trim() ?? string.Empty;
        company.PhoneNumber = request.PhoneNumber?.Trim()
            ?? string.Empty;
        company.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return MapToResponse(company);
    }

    public async Task<bool> DeleteCompanyAsync(int id)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(company => company.Id == id);

        if (company is null)
        {
            return false;
        }

        var hasUsers = await _context.Users
            .AnyAsync(user => user.CompanyId == id);

        var hasGroups = await _context.Groups
            .AnyAsync(group => group.CompanyId == id);

        if (hasUsers || hasGroups)
        {
            return false;
        }

        _context.Companies.Remove(company);
        await _context.SaveChangesAsync();

        return true;
    }

    private static CompanyResponseDto MapToResponse(
        Company company)
    {
        return new CompanyResponseDto
        {
            Id = company.Id,
            Name = company.Name,
            Email = company.Email,
            PhoneNumber = company.PhoneNumber,
            IsActive = company.IsActive
        };
    }
}
