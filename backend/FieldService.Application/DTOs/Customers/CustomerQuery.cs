using FieldService.Application.Common;

namespace FieldService.Application.DTOs.Customers;

// Inherits Page, PageSize, SortBy, SortDirection and Search from PagedQuery.
// Example: GET /api/customers?page=1&pageSize=20&search=ali&city=Tirana&sortBy=name&sortDirection=asc
public class CustomerQuery : PagedQuery
{
    public string? City { get; set; }

    public CustomerArchiveFilter Archive { get; set; } = CustomerArchiveFilter.Active;

    // true: only customers with open (New or InProgress) tasks. false: only customers with none. null: everyone.
    public bool? HasOpenTasks { get; set; }
}