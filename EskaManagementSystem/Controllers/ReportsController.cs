using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ESKAOnly")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("users-groups")]
    public async Task<IActionResult> GetUsersGroupsReport(
        [FromQuery] int? companyId,
        [FromQuery] string? search)
    {
        var report = await _reportService.GetUsersGroupsReportAsync(
            companyId,
            search);

        return Ok(report);
    }
}
