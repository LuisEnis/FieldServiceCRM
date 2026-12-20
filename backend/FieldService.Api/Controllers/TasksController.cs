using FieldService.Application.Common;
using FieldService.Application.DTOs.ServiceTasks;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldService.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize(Roles = Roles.Manager + "," + Roles.Coordinator + "," + Roles.Worker)]   // the default for every endpoint below
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks)
    {
        _tasks = tasks;
    }

    // Managers and workers. The service shows workers only their own tasks.
    [HttpGet]
    public async Task<ActionResult<PagedResult<TaskListItemDto>>> GetPaged(
        [FromQuery] TaskQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.GetByIdAsync(id, cancellationToken));
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpPost]
    public async Task<ActionResult<TaskDetailDto>> Create(
        CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await _tasks.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskDetailDto>> Update(
        int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.UpdateAsync(id, request, cancellationToken));
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpPost("{id:int}/assign")]
    public async Task<ActionResult<TaskDetailDto>> Assign(
        int id, AssignTaskRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.AssignAsync(id, request, cancellationToken));
    }

    // Managers and workers (a worker only on their own tasks).
    [HttpPost("{id:int}/status")]
    public async Task<ActionResult<TaskDetailDto>> ChangeStatus(
        int id, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _tasks.ChangeStatusAsync(id, request, cancellationToken));
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpPost("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        await _tasks.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = Roles.ManagerOrCoordinator)]
    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        await _tasks.RestoreAsync(id, cancellationToken);
        return NoContent();
    }

    // Managers and workers (a worker only on their own tasks).
    [HttpPost("{id:int}/notes")]
    public async Task<ActionResult<TaskNoteDto>> AddNote(
        int id, AddTaskNoteRequest request, CancellationToken cancellationToken)
    {
        var note = await _tasks.AddNoteAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, note);
    }
}