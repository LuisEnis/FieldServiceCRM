using FieldService.Application.Common;
using FieldService.Application.DTOs.ServiceTasks;

namespace FieldService.Application.Interfaces.Services;

public interface ITaskService
{
    Task<PagedResult<TaskListItemDto>> GetPagedAsync(TaskQuery query, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> AssignAsync(int id, AssignTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDetailDto> ChangeStatusAsync(int id, ChangeTaskStatusRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(int id, CancellationToken cancellationToken = default);
    Task RestoreAsync(int id, CancellationToken cancellationToken = default);
    Task<TaskNoteDto> AddNoteAsync(int id, AddTaskNoteRequest request, CancellationToken cancellationToken = default);
}