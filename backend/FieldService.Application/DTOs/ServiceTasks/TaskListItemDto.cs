using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.ServiceTasks;

// What a row in the tasks list needs.
public class TaskListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public ServiceCategory Category { get; set; }
    public TaskPriority Priority { get; set; }
    public ServiceTaskStatus Status { get; set; }
    public bool IsOverdue { get; set; }

    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? DueDateUtc { get; set; }

    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public int? AssignedWorkerId { get; set; }
    public string? AssignedWorkerName { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}