using FieldService.Application.Common;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.ServiceTasks;

// Inherits Page, PageSize, SortBy, SortDirection and Search from PagedQuery.
// Search matches the title, description and customer name.
// For workers the service ignores AssignedWorkerId and Unassigned and shows only their own tasks.
public class TaskQuery : PagedQuery
{
    public TaskStatusFilter Status { get; set; } = TaskStatusFilter.Active;

    public int? CustomerId { get; set; }
    public int? AssignedWorkerId { get; set; }
    public bool Unassigned { get; set; }

    public ServiceCategory? Category { get; set; }
    public TaskPriority? Priority { get; set; }

    public DateTime? DueFromUtc { get; set; }
    public DateTime? DueToUtc { get; set; }
}