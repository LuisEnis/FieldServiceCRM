using System.Linq.Expressions;
using FieldService.Application.Common;
using FieldService.Application.DTOs.Admin;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Domain.Common;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class AdminCompanyRepository : IAdminCompanyRepository
{
    private const int ExpiringSoonDays = 14;

    private readonly AppDbContext _db;

    public AdminCompanyRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CompanyDto>> GetPagedAsync(
        CompanyQuery query, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var soon = nowUtc.AddDays(ExpiringSoonDays);

        // The platform company is never listed. Companies have no tenant filter, so this sees all of them.
        IQueryable<Company> companies = _db.Companies.AsNoTracking().Where(c => !c.IsPlatform);

        // These rules must match Company.HasAccess.
        companies = query.Status switch
        {
            CompanyStatusFilter.Active => companies.Where(c =>
                c.IsActive && (c.SubscriptionEndsAtUtc == null || c.SubscriptionEndsAtUtc > nowUtc)),
            CompanyStatusFilter.ExpiringSoon => companies.Where(c =>
                c.IsActive &&
                c.SubscriptionEndsAtUtc != null &&
                c.SubscriptionEndsAtUtc > nowUtc &&
                c.SubscriptionEndsAtUtc <= soon),
            CompanyStatusFilter.Expired => companies.Where(c =>
                c.IsActive && c.SubscriptionEndsAtUtc != null && c.SubscriptionEndsAtUtc <= nowUtc),
            CompanyStatusFilter.Disabled => companies.Where(c => !c.IsActive),
            _ => companies
        };

        if (query.Plan is not null)
        {
            companies = companies.Where(c => c.Plan == query.Plan);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            companies = companies.Where(c => c.Name.Contains(term));
        }

        // Count first (with the filters, without paging), then fetch only the requested page.
        var totalCount = await companies.CountAsync(cancellationToken);

        companies = ApplySorting(companies, query);

        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);

        // The usage counts are calculated here, after paging, so only the companies on this page are counted.
        var items = await companies
            .Skip(skip)
            .Take(query.PageSize)
            .Select(ToDto(nowUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<CompanyDto>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<CompanyDto?> GetByIdAsync(
        int id, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return _db.Companies
            .AsNoTracking()
            .Where(c => c.Id == id && !c.IsPlatform)
            .Select(ToDto(nowUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ManagerDto>> GetManagersAsync(
        int companyId, CancellationToken cancellationToken = default)
    {
        // Users have no automatic tenant filter, so the company is checked here.
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId)
            .Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Manager)))
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Select(u => new ManagerDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                IsActive = u.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    // Translated to SQL as part of the query. The counts deliberately skip the tenant filter, and they only count.
    private Expression<Func<Company, CompanyDto>> ToDto(DateTime nowUtc) => c => new CompanyDto
    {
        Id = c.Id,
        Name = c.Name,
        Plan = c.Plan,
        IsActive = c.IsActive,
        SubscriptionEndsAtUtc = c.SubscriptionEndsAtUtc,
        CreatedAtUtc = c.CreatedAtUtc,

        // Must match Company.HasAccess: disabled wins, then expired, otherwise active.
        Status = !c.IsActive
            ? CompanyStatus.Disabled
            : (c.SubscriptionEndsAtUtc != null && c.SubscriptionEndsAtUtc <= nowUtc)
                ? CompanyStatus.Expired
                : CompanyStatus.Active,

        ManagerCount = _db.UserRoles.Count(ur =>
            _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Manager) &&
            _db.Users.Any(u => u.Id == ur.UserId && u.CompanyId == c.Id)),

        ActiveWorkerCount = _db.UserRoles.Count(ur =>
            _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Worker) &&
            _db.Users.Any(u => u.Id == ur.UserId && u.CompanyId == c.Id && u.IsActive)),

        CustomerCount = _db.Customers
            .IgnoreQueryFilters()
            .Count(customer => customer.CompanyId == c.Id && !customer.IsArchived),

        OpenTaskCount = _db.ServiceTasks
            .IgnoreQueryFilters()
            .Count(task => task.CompanyId == c.Id &&
                (task.Status == ServiceTaskStatus.New || task.Status == ServiceTaskStatus.InProgress))
    };

    private static IQueryable<Company> ApplySorting(IQueryable<Company> companies, CompanyQuery query)
    {
        var descending = query.SortDirection == SortDirection.Desc;

        // Only these names are accepted from the client; anything else falls back to the company name.
        IOrderedQueryable<Company> ordered = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "createdat" => descending
                ? companies.OrderByDescending(c => c.CreatedAtUtc)
                : companies.OrderBy(c => c.CreatedAtUtc),
            "plan" => descending
                ? companies.OrderByDescending(c => c.Plan)
                : companies.OrderBy(c => c.Plan),

            // Companies without an end date always go last, in either direction.
            "endsat" => descending
                ? companies.OrderBy(c => c.SubscriptionEndsAtUtc == null).ThenByDescending(c => c.SubscriptionEndsAtUtc)
                : companies.OrderBy(c => c.SubscriptionEndsAtUtc == null).ThenBy(c => c.SubscriptionEndsAtUtc),

            _ => descending
                ? companies.OrderByDescending(c => c.Name)
                : companies.OrderBy(c => c.Name)
        };

        // A tie-breaker keeps the order stable between pages.
        return ordered.ThenBy(c => c.Id);
    }
}