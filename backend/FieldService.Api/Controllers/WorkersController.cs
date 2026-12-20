using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FieldService.Application.DTOs.Auth;

namespace FieldService.Api.Controllers;

[ApiController]
[Route("api/workers")]
[Authorize(Roles = Roles.ManagerOrCoordinator)]   // every endpoint below is Manager/Coordinator-only
public class WorkersController : ControllerBase
{
    private readonly IWorkerService _workers;

    public WorkersController(IWorkerService workers)
    {
        _workers = workers;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<WorkerDto>>> GetPaged(
        [FromQuery] WorkerQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _workers.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkerDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _workers.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<WorkerDto>> Create(
        CreateWorkerRequest request, CancellationToken cancellationToken)
    {
        var worker = await _workers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = worker.Id }, worker);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<WorkerDto>> Update(
        int id, UpdateWorkerRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _workers.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/deactivate")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await _workers.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/activate")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        await _workers.ActivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/reset-password")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> ResetPassword(
    int id, SetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _workers.ResetPasswordAsync(id, request, cancellationToken);
        return NoContent();
    }
}