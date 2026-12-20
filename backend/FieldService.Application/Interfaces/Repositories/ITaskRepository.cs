using FieldService.Application.Common;
using FieldService.Application.DTOs.ServiceTasks;
using FieldService.Domain.Entities;

namespace FieldService.Application.Interfaces.Repositories;

public interface ITaskRepository
{
    // Includes the customer. nowUtc decides what counts as overdue.
    // Paging, sorting and filtering all happen in SQL.
    Task<PagedResult<ServiceTask>> GetPagedAsync(
        TaskQuery query, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Tracked and with the customer, for making changes. Null for other companies' tasks too.
    Task<ServiceTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Not tracked, with the customer and the notes (oldest first), for showing the full task.
    Task<ServiceTask?> GetByIdWithNotesAsync(int id, CancellationToken cancellationToken = default);

    // These stage the change; nothing is saved until IUnitOfWork.SaveChangesAsync.
    Task AddAsync(ServiceTask task, CancellationToken cancellationToken = default);
    Task AddNoteAsync(TaskNote note, CancellationToken cancellationToken = default);

    // All the dashboard counts in a single database query. Archived tasks are never counted.
    // assignedWorkerId limits the counts to one worker's tasks; null means the whole company.
    // Unassigned = open tasks with no worker. CompletedSince = tasks completed at or after completedSinceUtc.
    Task<TaskCounts> GetCountsAsync(
        int? assignedWorkerId, DateTime nowUtc, DateTime completedSinceUtc,
        CancellationToken cancellationToken = default);

    // How many New or in-progress tasks are assigned to this user, within the current company.
    Task<int> CountOpenAssignedAsync(int workerId, CancellationToken cancellationToken = default);
}