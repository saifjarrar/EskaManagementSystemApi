
using EskaManagementSystem.Entities.DTOs.Company;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ESKAOnly")]
public class CompaniesController : ControllerBase
{
    private readonly ICompanyService _companyService;

    public CompaniesController(ICompanyService companyService)
    {
        _companyService = companyService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateCompany(
        CreateCompanyRequestDto request)
    {
        try
        {
            var company = await _companyService.CreateCompanyAsync(request);

            return CreatedAtAction(
                nameof(GetCompanyById),
                new { id = company.Id },
                company);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetCompanies(
        [FromQuery] string? search)
    {
        var companies = await _companyService.GetCompaniesAsync(search);

        return Ok(companies);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCompanyById(int id)
    {
        var company = await _companyService.GetCompanyByIdAsync(id);

        if (company is null)
        {
            return NotFound(new
            {
                message = "Company not found."
            });
        }

        return Ok(company);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCompany(
        int id,
        UpdateCompanyRequestDto request)
    {
        try
        {
            var company = await _companyService.UpdateCompanyAsync(
                id,
                request);

            if (company is null)
            {
                return NotFound(new
                {
                    message = "Company not found."
                });
            }

            return Ok(company);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCompany(int id)
    {
        var existingCompany =
            await _companyService.GetCompanyByIdAsync(id);

        if (existingCompany is null)
        {
            return NotFound(new
            {
                message = "Company not found."
            });
        }

        var deleted = await _companyService.DeleteCompanyAsync(id);

        if (!deleted)
        {
            return Conflict(new
            {
                message = "Cannot delete this company because it has users or groups."
            });
        }

        return Ok(new
        {
            message = "Company deleted successfully."
        });
    }
}
