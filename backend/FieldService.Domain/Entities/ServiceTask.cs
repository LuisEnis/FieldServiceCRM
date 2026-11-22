using FieldService.Domain.Common;
using FieldService.Domain.Enums;

namespace FieldService.Domain.Entities;

public class ServiceTask : TenantEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SiteAddress { get; set; }   // job location if different from the customer's address

    public ServiceCategory Category { get; set; } = ServiceCategory.Other;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public ServiceTaskStatus Status { get; set; } = ServiceTaskStatus.New;

    public DateTime? ScheduledAtUtc { get; set; }
    public DateTime? DueDateUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public int? AssignedWorkerId { get; set; }  // user id; the relationship is configured in AppDbContext
    public int CreatedById { get; set; }

    public ICollection<TaskNote> Notes { get; set; } = new List<TaskNote>();

    // The single definition of "overdue", used when building responses. It isn't stored in the database,
    // because it depends on the current time. The repository filter must apply the same rule in SQL.
    public bool IsOverdue(DateTime nowUtc) =>
        DueDateUtc is not null
        && DueDateUtc < nowUtc
        && (Status == ServiceTaskStatus.New || Status == ServiceTaskStatus.InProgress);
}