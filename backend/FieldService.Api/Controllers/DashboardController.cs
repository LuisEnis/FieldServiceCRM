using FieldService.Application.DTOs.Dashboard;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldService.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpGet("manager")]
    public async Task<ActionResult<ManagerDashboardDto>> GetManagerDashboard(CancellationToken cancellationToken)
    {
        return Ok(await _dashboard.GetManagerDashboardAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Worker)]
    [HttpGet("worker")]
    public async Task<ActionResult<WorkerDashboardDto>> GetWorkerDashboard(CancellationToken cancellationToken)
    {
        return Ok(await _dashboard.GetWorkerDashboardAsync(cancellationToken));
    }
}