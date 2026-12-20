using FieldService.Application.Common;

namespace FieldService.Application.DTOs.Workers;

// Inherits Page, PageSize, SortBy, SortDirection and Search from PagedQuery.
// Example: GET /api/workers?search=ali&status=All&role=2&sortBy=role
public class WorkerQuery : PagedQuery
{
    public WorkerStatusFilter Status { get; set; } = WorkerStatusFilter.Active;

    // Null shows everyone on the team. Worker or Coordinator shows only that role.
    public TeamRole? Role { get; set; }
}