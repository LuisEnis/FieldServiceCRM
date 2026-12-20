using FieldService.Application.DTOs.Customers;
using FieldService.Application.DTOs.Dashboard;
using FieldService.Application.DTOs.ServiceTasks;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;

namespace FieldService.Application.Services;

public class DashboardService : IDashboardService
{
    private const int ManagerListSize = 5;
    private const int WorkerListSize = 10;
    private const int WindowDays = 7;   // "recently completed" and "due soon" both look 7 days from now

    private readonly ITaskRepository _taskRepository;
    private readonly ICustomerRepository _customers;
    private readonly ITaskService _taskService;
    private readonly ICurrentUser _currentUser;

    public DashboardService(
        ITaskRepository taskRepository,
        ICustomerRepository customers,
        ITaskService taskService,
        ICurrentUser currentUser)
    {
        _taskRepository = taskRepository;
        _customers = customers;
        _taskService = taskService;
        _currentUser = currentUser;
    }

    public async Task<ManagerDashboardDto> GetManagerDashboardAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsManagerOrCoordinator)
        {
            throw new ForbiddenException("Only a manager or a coordinator can see this dashboard.");
        }

        var now = DateTime.UtcNow;

        var counts = await _taskRepository.GetCountsAsync(
            assignedWorkerId: null, now, now.AddDays(-WindowDays), cancellationToken);

        // "Who still needs help": we only need the total, so a page of one is enough.
        var customersWithOpenTasks = await _customers.GetPagedAsync(
            new CustomerQuery { HasOpenTasks = true, PageSize = 1 }, cancellationToken);

        // These queries run one after another, because a DbContext can't run two at the same time.
        // The lists go through TaskService, so names and visibility rules stay in one place.
        var overdue = await _taskService.GetPagedAsync(
            new TaskQuery { Status = TaskStatusFilter.Overdue, PageSize = ManagerListSize },
            cancellationToken);

        var dueSoon = await _taskService.GetPagedAsync(
            new TaskQuery
            {
                Status = TaskStatusFilter.Open,
                DueFromUtc = now,
                DueToUtc = now.AddDays(WindowDays),
                PageSize = ManagerListSize
            },
            cancellationToken);

        var unassigned = await _taskService.GetPagedAsync(
            new TaskQuery { Status = TaskStatusFilter.Open, Unassigned = true, PageSize = ManagerListSize },
            cancellationToken);

        return new ManagerDashboardDto
        {
            GeneratedAtUtc = now,
            NewTasks = counts.New,
            InProgressTasks = counts.InProgress,
            OverdueTasks = counts.Overdue,
            UnassignedTasks = counts.Unassigned,
            CompletedLast7Days = counts.CompletedSince,
            CustomersWithOpenTasks = customersWithOpenTasks.TotalCount,
            Overdue = overdue.Items,
            DueSoon = dueSoon.Items,
            Unassigned = unassigned.Items
        };
    }

    public async Task<WorkerDashboardDto> GetWorkerDashboardAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(Roles.Worker))
        {
            throw new ForbiddenException("Only a worker can see this dashboard.");
        }

        var userId = _currentUser.UserId ?? throw new UnauthorizedException("You must be logged in.");
        var now = DateTime.UtcNow;

        var counts = await _taskRepository.GetCountsAsync(
            userId, now, now.AddDays(-WindowDays), cancellationToken);

        // Open tasks, soonest due date first. AssignedWorkerId is set explicitly as well,
        // on top of the worker restriction TaskService already applies.
        var next = await _taskService.GetPagedAsync(
            new TaskQuery
            {
                Status = TaskStatusFilter.Open,
                AssignedWorkerId = userId,
                PageSize = WorkerListSize
            },
            cancellationToken);

        return new WorkerDashboardDto
        {
            GeneratedAtUtc = now,
            NewTasks = counts.New,
            InProgressTasks = counts.InProgress,
            OverdueTasks = counts.Overdue,
            CompletedLast7Days = counts.CompletedSince,
            NextTasks = next.Items
        };
    }
}