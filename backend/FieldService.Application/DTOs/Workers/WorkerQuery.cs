using FieldService.Application.Common;

namespace FieldService.Application.DTOs.Workers;

// Inherits Page, PageSize, SortBy, SortDirection and Search from PagedQuery.
// Example: GET /api/workers?search=ali&status=All&sortBy=email
public class WorkerQuery : PagedQuery
{
    public WorkerStatusFilter Status { get; set; } = WorkerStatusFilter.Active;
}