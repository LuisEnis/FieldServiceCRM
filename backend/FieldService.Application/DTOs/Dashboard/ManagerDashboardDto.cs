using FieldService.Application.DTOs.ServiceTasks;

namespace FieldService.Application.DTOs.Dashboard;

public class ManagerDashboardDto
{
    public DateTime GeneratedAtUtc { get; set; }

    // Task counts (archived tasks are never counted).
    public int NewTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int UnassignedTasks { get; set; }      // open tasks with no worker
    public int CompletedLast7Days { get; set; }

    // Customers who still have at least one open task.
    public int CustomersWithOpenTasks { get; set; }

    // The few most urgent of each. The full lists come from GET /api/tasks with the matching filter.
    public IReadOnlyList<TaskListItemDto> Overdue { get; set; } = Array.Empty<TaskListItemDto>();
    public IReadOnlyList<TaskListItemDto> DueSoon { get; set; } = Array.Empty<TaskListItemDto>();
    public IReadOnlyList<TaskListItemDto> Unassigned { get; set; } = Array.Empty<TaskListItemDto>();
}