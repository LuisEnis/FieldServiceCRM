using System.ComponentModel.DataAnnotations;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.ServiceTasks;

public class CreateTaskRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Description { get; set; }

    // Only needed when the job is somewhere other than the customer's address.
    [MaxLength(300)]
    public string? SiteAddress { get; set; }

    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; } = ServiceCategory.Other;

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? DueDateUtc { get; set; }

    // Team plan: the manager can pick a worker here, or leave it empty. Solo plan: ignored, the one worker gets it.
    public int? AssignedWorkerId { get; set; }
}