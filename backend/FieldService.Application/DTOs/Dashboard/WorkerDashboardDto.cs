using FieldService.Application.DTOs.ServiceTasks;

namespace FieldService.Application.DTOs.Dashboard;

// Everything here concerns only the logged-in worker's own tasks.
public class WorkerDashboardDto
{
    public DateTime GeneratedAtUtc { get; set; }

    public int NewTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int CompletedLast7Days { get; set; }

    // Their open tasks, most urgent first (tasks without a due date come last).
    public IReadOnlyList<TaskListItemDto> NextTasks { get; set; } = Array.Empty<TaskListItemDto>();
}