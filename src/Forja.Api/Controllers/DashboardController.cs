using Forja.Application.DTOs;
using Forja.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Personal")]
public class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboardService;

    public DashboardController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken ct)
    {
        var result = await _dashboardService.GetSummaryAsync(ct);
        return Ok(result);
    }

    [HttpGet("birthdays")]
    public async Task<ActionResult<BirthdaysResponse>> Birthdays(CancellationToken ct)
    {
        var result = await _dashboardService.GetBirthdaysAsync(ct);
        return Ok(result);
    }
}
