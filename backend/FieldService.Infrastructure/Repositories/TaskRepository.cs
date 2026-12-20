using FieldService.Application.Common;
using FieldService.Application.DTOs.ServiceTasks;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _db;

    public TaskRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ServiceTask>> GetPagedAsync(
        TaskQuery query, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        // The company filter from AppDbContext is already applied to this query.
        IQueryable<ServiceTask> tasks = _db.ServiceTasks
            .AsNoTracking()
            .Include(t => t.Customer);

        // "Overdue" must follow the same rule as ServiceTask.IsOverdue, written here as SQL.
        tasks = query.Status switch
        {
            TaskStatusFilter.New => tasks.Where(t => t.Status == ServiceTaskStatus.New),
            TaskStatusFilter.InProgress => tasks.Where(t => t.Status == ServiceTaskStatus.InProgress),
            TaskStatusFilter.Open => tasks.Where(t =>
                t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress),
            TaskStatusFilter.Overdue => tasks.Where(t =>
                t.DueDateUtc != null &&
                t.DueDateUtc < nowUtc &&
                (t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress)),
            TaskStatusFilter.Done => tasks.Where(t => t.Status == ServiceTaskStatus.Done),
            TaskStatusFilter.Archived => tasks.Where(t => t.Status == ServiceTaskStatus.Archived),
            TaskStatusFilter.All => tasks,
            _ => tasks.Where(t => t.Status != ServiceTaskStatus.Archived)
        };

        if (query.CustomerId is not null)
        {
            tasks = tasks.Where(t => t.CustomerId == query.CustomerId);
        }

        if (query.Unassigned)
        {
            tasks = tasks.Where(t => t.AssignedWorkerId == null);
        }
        else if (query.AssignedWorkerId is not null)
        {
            tasks = tasks.Where(t => t.AssignedWorkerId == query.AssignedWorkerId);
        }

        if (query.Category is not null)
        {
            tasks = tasks.Where(t => t.Category == query.Category);
        }

        if (query.Priority is not null)
        {
            tasks = tasks.Where(t => t.Priority == query.Priority);
        }

        if (query.DueFromUtc is not null)
        {
            tasks = tasks.Where(t => t.DueDateUtc >= query.DueFromUtc);
        }

        if (query.DueToUtc is not null)
        {
            tasks = tasks.Where(t => t.DueDateUtc <= query.DueToUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            tasks = tasks.Where(t =>
                t.Title.Contains(term) ||
                (t.Description != null && t.Description.Contains(term)) ||
                t.Customer.Name.Contains(term));
        }

        // Count first (with the filters, without paging), then fetch only the requested page.
        var totalCount = await tasks.CountAsync(cancellationToken);

        tasks = ApplySorting(tasks, query);

        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);

        var items = await tasks
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ServiceTask>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<ServiceTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Tracked on purpose: the service changes it and IUnitOfWork saves the changes.
        return _db.ServiceTasks
            .Include(t => t.Customer)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public Task<ServiceTask?> GetByIdWithNotesAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.ServiceTasks
            .AsNoTracking()
            .Include(t => t.Customer)
            .Include(t => t.Notes.OrderBy(n => n.CreatedAtUtc).ThenBy(n => n.Id))
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task AddAsync(ServiceTask task, CancellationToken cancellationToken = default)
    {
        await _db.ServiceTasks.AddAsync(task, cancellationToken);
    }

    public async Task AddNoteAsync(TaskNote note, CancellationToken cancellationToken = default)
    {
        await _db.TaskNotes.AddAsync(note, cancellationToken);
    }

    public Task<int> CountOpenAssignedAsync(int workerId, CancellationToken cancellationToken = default)
    {
        return _db.ServiceTasks.CountAsync(
            t => t.AssignedWorkerId == workerId &&
                 (t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress),
            cancellationToken);
    }

    public async Task<TaskCounts> GetCountsAsync(
    int? assignedWorkerId, DateTime nowUtc, DateTime completedSinceUtc,
    CancellationToken cancellationToken = default)
    {
        // The company filter from AppDbContext is already applied. Archived tasks are never counted.
        var tasks = _db.ServiceTasks
            .AsNoTracking()
            .Where(t => t.Status != ServiceTaskStatus.Archived);

        if (assignedWorkerId is not null)
        {
            tasks = tasks.Where(t => t.AssignedWorkerId == assignedWorkerId);
        }

        // Grouping by a constant puts every row in one group, so all five counts
        // are calculated by the database in one single query.
        var counts = await tasks
            .GroupBy(_ => 1)
            .Select(g => new
            {
                New = g.Count(t => t.Status == ServiceTaskStatus.New),
                InProgress = g.Count(t => t.Status == ServiceTaskStatus.InProgress),

                // Same rule as ServiceTask.IsOverdue and the Overdue filter in GetPagedAsync.
                Overdue = g.Count(t =>
                    t.DueDateUtc != null &&
                    t.DueDateUtc < nowUtc &&
                    (t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress)),

                Unassigned = g.Count(t =>
                    t.AssignedWorkerId == null &&
                    (t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress)),

                CompletedSince = g.Count(t =>
                    t.Status == ServiceTaskStatus.Done && t.CompletedAtUtc >= completedSinceUtc)
            })
            .FirstOrDefaultAsync(cancellationToken);

        // With no tasks at all there is no group, so the result is null: report zeros.
        return counts is null
            ? new TaskCounts(0, 0, 0, 0, 0)
            : new TaskCounts(counts.New, counts.InProgress, counts.Overdue, counts.Unassigned, counts.CompletedSince);
    }

    private static IQueryable<ServiceTask> ApplySorting(IQueryable<ServiceTask> tasks, TaskQuery query)
    {
        var descending = query.SortDirection == SortDirection.Desc;

        // Only these names are accepted from the client; anything else falls back to the due date.
        IOrderedQueryable<ServiceTask> ordered = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "title" => descending ? tasks.OrderByDescending(t => t.Title) : tasks.OrderBy(t => t.Title),
            "priority" => descending ? tasks.OrderByDescending(t => t.Priority) : tasks.OrderBy(t => t.Priority),
            "status" => descending ? tasks.OrderByDescending(t => t.Status) : tasks.OrderBy(t => t.Status),
            "customer" => descending ? tasks.OrderByDescending(t => t.Customer.Name) : tasks.OrderBy(t => t.Customer.Name),
            "createdat" => descending ? tasks.OrderByDescending(t => t.CreatedAtUtc) : tasks.OrderBy(t => t.CreatedAtUtc),

            // Tasks without a due date always go last, in either direction.
            _ => descending
                ? tasks.OrderBy(t => t.DueDateUtc == null).ThenByDescending(t => t.DueDateUtc)
                : tasks.OrderBy(t => t.DueDateUtc == null).ThenBy(t => t.DueDateUtc)
        };

        // A tie-breaker keeps the order stable between pages.
        return ordered.ThenBy(t => t.Id);
    }
}