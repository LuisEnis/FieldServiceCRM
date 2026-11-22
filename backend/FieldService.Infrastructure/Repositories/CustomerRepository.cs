using FieldService.Application.Common;
using FieldService.Application.DTOs.Customers;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public CustomerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<Customer>> GetPagedAsync(
        CustomerQuery query, CancellationToken cancellationToken = default)
    {
        // The company filter from AppDbContext is already applied to this query.
        IQueryable<Customer> customers = _db.Customers.AsNoTracking();

        customers = query.Archive switch
        {
            CustomerArchiveFilter.Archived => customers.Where(c => c.IsArchived),
            CustomerArchiveFilter.All => customers,
            _ => customers.Where(c => !c.IsArchived)
        };

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            customers = customers.Where(c => c.City == city);
        }

        if (query.HasOpenTasks is not null)
        {
            var wantsOpen = query.HasOpenTasks.Value;

            customers = wantsOpen
                ? customers.Where(c => c.Tasks.Any(t =>
                    t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress))
                : customers.Where(c => !c.Tasks.Any(t =>
                    t.Status == ServiceTaskStatus.New || t.Status == ServiceTaskStatus.InProgress));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            customers = customers.Where(c =>
                c.Name.Contains(term) ||
                c.Phone.Contains(term) ||
                c.Address.Contains(term) ||
                (c.Email != null && c.Email.Contains(term)));
        }

        // Count first (with the filters, without paging), then fetch only the requested page.
        var totalCount = await customers.CountAsync(cancellationToken);

        customers = ApplySorting(customers, query);

        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);

        var items = await customers
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Customer>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Tracked on purpose: the service edits it and IUnitOfWork saves the changes.
        return _db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        await _db.Customers.AddAsync(customer, cancellationToken);
    }

    private static IQueryable<Customer> ApplySorting(IQueryable<Customer> customers, CustomerQuery query)
    {
        var descending = query.SortDirection == SortDirection.Desc;

        // Only these names are accepted from the client; anything else falls back to sorting by name.
        var ordered = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "city" => descending ? customers.OrderByDescending(c => c.City) : customers.OrderBy(c => c.City),
            "phone" => descending ? customers.OrderByDescending(c => c.Phone) : customers.OrderBy(c => c.Phone),
            "createdat" => descending ? customers.OrderByDescending(c => c.CreatedAtUtc) : customers.OrderBy(c => c.CreatedAtUtc),
            _ => descending ? customers.OrderByDescending(c => c.Name) : customers.OrderBy(c => c.Name)
        };

        // A tie-breaker makes the order stable, so a customer can't appear on two pages or none.
        return ordered.ThenBy(c => c.Id);
    }
}