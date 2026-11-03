namespace FieldService.Application.Common;

// Base class for every list request. Feature-specific filters (status, customer, etc.)
// will inherit from it, for example CustomerQuery : PagedQuery.
public class PagedQuery
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private int _page = 1;
    private int _pageSize = DefaultPageSize;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaxPageSize);
    }

    public string? SortBy { get; set; }

    public SortDirection SortDirection { get; set; } = SortDirection.Asc;

    public string? Search { get; set; }
}