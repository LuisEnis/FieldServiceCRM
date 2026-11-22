namespace FieldService.Application.DTOs.ServiceTasks;

// The full task, with what a worker needs in the field: where to go and who to call.
public class TaskDetailDto : TaskListItemDto
{
    public string? Description { get; set; }
    public string? SiteAddress { get; set; }

    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;

    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public IReadOnlyList<TaskNoteDto> Notes { get; set; } = Array.Empty<TaskNoteDto>();
}