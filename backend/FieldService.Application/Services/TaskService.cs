using FieldService.Application.Common;
using FieldService.Application.DTOs.ServiceTasks;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Abstractions;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;

namespace FieldService.Application.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _tasks;
    private readonly ICustomerRepository _customers;
    private readonly IWorkerRepository _workers;
    private readonly ICompanyRepository _companies;
    private readonly IUserDirectory _users;
    private readonly ITenantProvider _tenant;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public TaskService(
        ITaskRepository tasks,
        ICustomerRepository customers,
        IWorkerRepository workers,
        ICompanyRepository companies,
        IUserDirectory users,
        ITenantProvider tenant,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _tasks = tasks;
        _customers = customers;
        _workers = workers;
        _companies = companies;
        _users = users;
        _tenant = tenant;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    // Both come from the logged-in user's token, never from the request.
    private int CurrentCompanyId =>
        _tenant.CompanyId ?? throw new UnauthorizedException("No company found in the current session.");

    private int CurrentUserId =>
        _currentUser.UserId ?? throw new UnauthorizedException("You must be logged in.");

    // Managers and coordinators see every task of the company. Workers get the restricted view, so a missing role fails closed.
    private bool CanManageWork => _currentUser.IsManagerOrCoordinator;

    // ---------- Reading ----------

    public async Task<PagedResult<TaskListItemDto>> GetPagedAsync(
        TaskQuery query, CancellationToken cancellationToken = default)
    {
        if (!CanManageWork)
        {
            RestrictToCurrentWorker(query);
        }

        var now = DateTime.UtcNow;
        var page = await _tasks.GetPagedAsync(query, now, cancellationToken);

        var workerIds = page.Items
            .Where(t => t.AssignedWorkerId.HasValue)
            .Select(t => t.AssignedWorkerId!.Value);
        var names = await _users.GetFullNamesAsync(CurrentCompanyId, workerIds, cancellationToken);

        return page.Map(task => ToListItem(task, names, now));
    }

    public Task<TaskDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return GetDetailAsync(id, cancellationToken);
    }

    // ---------- Manager actions ----------

    public async Task<TaskDetailDto> CreateAsync(
        CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanManageWork();
        var companyId = CurrentCompanyId;

        var customer = await _customers.GetByIdAsync(request.CustomerId, cancellationToken)
                       ?? throw new NotFoundException("Customer", request.CustomerId);

        if (customer.IsArchived)
        {
            throw new BusinessRuleException("Archived customers can't get new tasks. Restore the customer first.");
        }

        var scheduled = ToUtc(request.ScheduledAtUtc);
        var due = ToUtc(request.DueDateUtc);
        ValidateDates(scheduled, due);
        EnsureDueDateNotInPast(due);

        var assigneeId = await ResolveAssigneeForNewTaskAsync(companyId, request.AssignedWorkerId, cancellationToken);

        var task = new ServiceTask
        {
            CustomerId = customer.Id,
            Title = request.Title.Trim(),
            Description = NullIfEmpty(request.Description),
            SiteAddress = NullIfEmpty(request.SiteAddress),
            Category = request.Category,
            Priority = request.Priority,
            Status = ServiceTaskStatus.New,
            ScheduledAtUtc = scheduled,
            DueDateUtc = due,
            AssignedWorkerId = assigneeId,
            CreatedById = CurrentUserId
            // CompanyId is stamped by AppDbContext.SaveChangesAsync from the logged-in user's token.
        };

        await _tasks.AddAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDetailAsync(task.Id, cancellationToken);
    }

    public async Task<TaskDetailDto> UpdateAsync(
        int id, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanManageWork();
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (task.Status == ServiceTaskStatus.Archived)
        {
            throw new BusinessRuleException("Archived tasks can't be edited. Restore the task first.");
        }

        var scheduled = ToUtc(request.ScheduledAtUtc);
        var due = ToUtc(request.DueDateUtc);
        ValidateDates(scheduled, due);

        // Only checked when the due date is being changed, so a manager can still edit an overdue task.
        if (due != task.DueDateUtc)
        {
            EnsureDueDateNotInPast(due);
        }

        task.Title = request.Title.Trim();
        task.Description = NullIfEmpty(request.Description);
        task.SiteAddress = NullIfEmpty(request.SiteAddress);
        task.Category = request.Category;
        task.Priority = request.Priority;
        task.ScheduledAtUtc = scheduled;
        task.DueDateUtc = due;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDetailAsync(task.Id, cancellationToken);
    }

    public async Task<TaskDetailDto> AssignAsync(
        int id, AssignTaskRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanManageWork();
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (task.Status == ServiceTaskStatus.Archived)
        {
            throw new BusinessRuleException("Archived tasks can't be reassigned. Restore the task first.");
        }

        if (task.Status == ServiceTaskStatus.Done)
        {
            throw new BusinessRuleException("Completed tasks can't be reassigned. Reopen the task first.");
        }

        if (request.WorkerId is not null)
        {
            await EnsureAssignableWorkerAsync(CurrentCompanyId, request.WorkerId.Value, cancellationToken);
        }

        task.AssignedWorkerId = request.WorkerId;   // null means unassigned
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDetailAsync(task.Id, cancellationToken);
    }

    public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageWork();
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (task.Status == ServiceTaskStatus.Archived)
        {
            return;   // already archived: nothing to do
        }

        task.Status = ServiceTaskStatus.Archived;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageWork();
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (task.Status != ServiceTaskStatus.Archived)
        {
            return;   // not archived: nothing to do
        }

        // Back to the status its timestamps imply.
        task.Status = task.CompletedAtUtc is not null ? ServiceTaskStatus.Done
                    : task.StartedAtUtc is not null ? ServiceTaskStatus.InProgress
                    : ServiceTaskStatus.New;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ---------- Manager and worker actions ----------

    public async Task<TaskDetailDto> ChangeStatusAsync(
        int id, ChangeTaskStatusRequest request, CancellationToken cancellationToken = default)
    {
        // For a worker this is "404" unless the task is assigned to them.
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (request.Status == ServiceTaskStatus.Archived)
        {
            throw new BusinessRuleException("Use the archive action to archive a task.");
        }

        if (task.Status == ServiceTaskStatus.Archived)
        {
            throw new BusinessRuleException("Archived tasks can't change status. Restore the task first.");
        }

        if (task.Status != request.Status)
        {
            if (!CanManageWork && !IsAllowedForWorker(task.Status, request.Status))
            {
                throw new ForbiddenException(
                    "Workers can start and complete their tasks, but only a manager can reopen them.");
            }

            ApplyStatus(task, request.Status, DateTime.UtcNow);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GetDetailAsync(task.Id, cancellationToken);
    }

    public async Task<TaskNoteDto> AddNoteAsync(
        int id, AddTaskNoteRequest request, CancellationToken cancellationToken = default)
    {
        var task = await GetVisibleTrackedAsync(id, cancellationToken);

        if (task.Status == ServiceTaskStatus.Archived)
        {
            throw new BusinessRuleException("Archived tasks can't get new notes. Restore the task first.");
        }

        var note = new TaskNote
        {
            TaskId = task.Id,
            AuthorId = CurrentUserId,
            Text = request.Text.Trim()
            // CompanyId is stamped by AppDbContext.SaveChangesAsync.
        };

        await _tasks.AddNoteAsync(note, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var names = await _users.GetFullNamesAsync(CurrentCompanyId, new[] { note.AuthorId }, cancellationToken);

        return new TaskNoteDto
        {
            Id = note.Id,
            Text = note.Text,
            AuthorId = note.AuthorId,
            AuthorName = names.GetValueOrDefault(note.AuthorId, "Unknown user"),
            CreatedAtUtc = note.CreatedAtUtc
        };
    }

    // ---------- Access rules ----------

    private void EnsureCanManageWork()
    {
        if (!CanManageWork)
        {
            throw new ForbiddenException("Only a manager or a coordinator can do this.");
        }
    }

    // Managers see every task of the company. Workers see only their own, and never archived ones.
    private bool CanSee(ServiceTask task) =>
        CanManageWork ||
        (task.AssignedWorkerId == CurrentUserId && task.Status != ServiceTaskStatus.Archived);

    // Tasks the user can't see are reported as "not found", so nobody learns whether an id exists.
    private async Task<ServiceTask> GetVisibleTrackedAsync(int id, CancellationToken cancellationToken)
    {
        var task = await _tasks.GetByIdAsync(id, cancellationToken);

        if (task is null || !CanSee(task))
        {
            throw new NotFoundException("Task", id);
        }

        return task;
    }

    // Whatever the client sent, a worker's list is forced to their own non-archived tasks.
    private void RestrictToCurrentWorker(TaskQuery query)
    {
        query.AssignedWorkerId = CurrentUserId;
        query.Unassigned = false;

        if (query.Status is TaskStatusFilter.Archived or TaskStatusFilter.All)
        {
            query.Status = TaskStatusFilter.Active;
        }
    }

    // ---------- Assignment rules ----------

    private async Task<int?> ResolveAssigneeForNewTaskAsync(
        int companyId, int? requestedWorkerId, CancellationToken cancellationToken)
    {
        var company = await _companies.GetByIdAsync(companyId, cancellationToken)
                      ?? throw new NotFoundException("Company", companyId);

        if (company.Plan == PlanType.Solo)
        {
            // Solo plan: the company's one active worker gets every new task automatically.
            var active = await _workers.GetPagedAsync(
                companyId,
                new WorkerQuery { Status = WorkerStatusFilter.Active, Role = TeamRole.Worker, PageSize = 1 },
                cancellationToken);

            return active.Items.FirstOrDefault()?.Id;
        }

        // Team plan: the manager picks a worker, or leaves the task unassigned.
        if (requestedWorkerId is null)
        {
            return null;
        }

        await EnsureAssignableWorkerAsync(companyId, requestedWorkerId.Value, cancellationToken);
        return requestedWorkerId;
    }

    private async Task EnsureAssignableWorkerAsync(int companyId, int workerId, CancellationToken cancellationToken)
    {
        var worker = await _workers.GetByIdAsync(companyId, workerId, cancellationToken)
                     ?? throw new NotFoundException("Worker", workerId);

        if (!worker.IsActive)
        {
            throw new BusinessRuleException("Tasks can't be assigned to a deactivated worker.");
        }

        if (worker.Role != TeamRole.Worker)
        {
            throw new BusinessRuleException("Tasks can only be assigned to workers.");
        }
    }

    // ---------- Status rules ----------

    // Workers can start a task, complete it, or complete it directly. Everything else is the manager's.
    private static bool IsAllowedForWorker(ServiceTaskStatus from, ServiceTaskStatus to) =>
        (from, to) is (ServiceTaskStatus.New, ServiceTaskStatus.InProgress)
            or (ServiceTaskStatus.InProgress, ServiceTaskStatus.Done)
            or (ServiceTaskStatus.New, ServiceTaskStatus.Done);

    private static void ApplyStatus(ServiceTask task, ServiceTaskStatus status, DateTime nowUtc)
    {
        switch (status)
        {
            case ServiceTaskStatus.New:
                task.StartedAtUtc = null;
                task.CompletedAtUtc = null;
                break;
            case ServiceTaskStatus.InProgress:
                task.StartedAtUtc ??= nowUtc;
                task.CompletedAtUtc = null;
                break;
            case ServiceTaskStatus.Done:
                task.StartedAtUtc ??= nowUtc;
                task.CompletedAtUtc = nowUtc;
                break;
        }

        task.Status = status;
    }

    // ---------- Building responses ----------

    // Reads the task again (with notes) after every change, so the response always shows what is stored.
    private async Task<TaskDetailDto> GetDetailAsync(int id, CancellationToken cancellationToken)
    {
        var task = await _tasks.GetByIdWithNotesAsync(id, cancellationToken);

        if (task is null || !CanSee(task))
        {
            throw new NotFoundException("Task", id);
        }

        var userIds = task.Notes.Select(n => n.AuthorId);
        if (task.AssignedWorkerId is int workerId)
        {
            userIds = userIds.Append(workerId);
        }

        var names = await _users.GetFullNamesAsync(CurrentCompanyId, userIds, cancellationToken);

        return ToDetail(task, names, DateTime.UtcNow);
    }

    private static TaskListItemDto ToListItem(
        ServiceTask task, IReadOnlyDictionary<int, string> names, DateTime nowUtc)
    {
        var dto = new TaskListItemDto();
        FillListItem(dto, task, names, nowUtc);
        return dto;
    }

    private static TaskDetailDto ToDetail(
        ServiceTask task, IReadOnlyDictionary<int, string> names, DateTime nowUtc)
    {
        var dto = new TaskDetailDto();
        FillListItem(dto, task, names, nowUtc);

        dto.Description = task.Description;
        dto.SiteAddress = task.SiteAddress;
        dto.CustomerPhone = task.Customer.Phone;
        dto.CustomerAddress = task.Customer.Address;
        dto.StartedAtUtc = task.StartedAtUtc;
        dto.CompletedAtUtc = task.CompletedAtUtc;
        dto.Notes = task.Notes
            .Select(n => new TaskNoteDto
            {
                Id = n.Id,
                Text = n.Text,
                AuthorId = n.AuthorId,
                AuthorName = names.GetValueOrDefault(n.AuthorId, "Unknown user"),
                CreatedAtUtc = n.CreatedAtUtc
            })
            .ToList();

        return dto;
    }

    private static void FillListItem(
        TaskListItemDto dto, ServiceTask task, IReadOnlyDictionary<int, string> names, DateTime nowUtc)
    {
        dto.Id = task.Id;
        dto.Title = task.Title;
        dto.Category = task.Category;
        dto.Priority = task.Priority;
        dto.Status = task.Status;
        dto.IsOverdue = task.IsOverdue(nowUtc);
        dto.ScheduledAtUtc = task.ScheduledAtUtc;
        dto.DueDateUtc = task.DueDateUtc;
        dto.CustomerId = task.CustomerId;
        dto.CustomerName = task.Customer.Name;
        dto.AssignedWorkerId = task.AssignedWorkerId;
        dto.AssignedWorkerName = task.AssignedWorkerId is int workerId && names.TryGetValue(workerId, out var name)
            ? name
            : null;
        dto.CreatedAtUtc = task.CreatedAtUtc;
    }

    // ---------- Small helpers ----------

    private static void ValidateDates(DateTime? scheduledUtc, DateTime? dueUtc)
    {
        if (scheduledUtc is not null && dueUtc is not null && dueUtc < scheduledUtc)
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["dueDateUtc"] = new[] { "The due date can't be earlier than the scheduled date." }
            });
        }
    }

    // A five-minute grace period, so a due date chosen "right now" isn't rejected because of a short delay.
    private static void EnsureDueDateNotInPast(DateTime? dueUtc)
    {
        if (dueUtc is not null && dueUtc < DateTime.UtcNow.AddMinutes(-5))
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["dueDateUtc"] = new[] { "The due date can't be in the past." }
            });
        }
    }

    // Whatever the client sent (UTC, local or unspecified), what is stored is always UTC.
    private static DateTime? ToUtc(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}