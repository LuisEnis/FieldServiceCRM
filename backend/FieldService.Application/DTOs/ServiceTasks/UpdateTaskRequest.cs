using System.ComponentModel.DataAnnotations;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.ServiceTasks;

// The task's details only. The customer, the assigned worker and the status have their own actions.
public class UpdateTaskRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Description { get; set; }

    [MaxLength(300)]
    public string? SiteAddress { get; set; }

    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; } = ServiceCategory.Other;

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? DueDateUtc { get; set; }
}