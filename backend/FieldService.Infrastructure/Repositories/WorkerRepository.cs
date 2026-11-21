using System.Linq.Expressions;
using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Domain.Common;
using FieldService.Infrastructure.Identity;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class WorkerRepository : IWorkerRepository
{
    // Translated to SQL as part of the query, so only these columns are read from the database.
    private static readonly Expression<Func<ApplicationUser, WorkerDto>> ToDto = u => new WorkerDto
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? string.Empty,
        IsActive = u.IsActive
    };

    private readonly AppDbContext _db;

    public WorkerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<WorkerDto>> GetPagedAsync(
        int companyId, WorkerQuery query, CancellationToken cancellationToken = default)
    {
        var workers = WorkersOf(companyId);

        workers = query.Status switch
        {
            WorkerStatusFilter.Inactive => workers.Where(u => !u.IsActive),
            WorkerStatusFilter.All => workers,
            _ => workers.Where(u => u.IsActive)
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            workers = workers.Where(u =>
                u.FullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var totalCount = await workers.CountAsync(cancellationToken);

        workers = ApplySorting(workers, query);

        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);

        var items = await workers
            .Skip(skip)
            .Take(query.PageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkerDto>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<WorkerDto?> GetByIdAsync(
        int companyId, int workerId, CancellationToken cancellationToken = default)
    {
        return WorkersOf(companyId)
            .Where(u => u.Id == workerId)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountActiveAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return WorkersOf(companyId).CountAsync(u => u.IsActive, cancellationToken);
    }

    // The company filter AND the role check live here, in one place: users of this company who have the Worker role.
    // Managers are excluded, so they never show up in the worker list.
    private IQueryable<ApplicationUser> WorkersOf(int companyId)
    {
        return _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId)
            .Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Worker)));
    }

    private static IQueryable<ApplicationUser> ApplySorting(IQueryable<ApplicationUser> workers, WorkerQuery query)
    {
        var descending = query.SortDirection == SortDirection.Desc;

        // Only these names are accepted from the client; anything else falls back to sorting by name.
        var ordered = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "email" => descending ? workers.OrderByDescending(u => u.Email) : workers.OrderBy(u => u.Email),
            _ => descending ? workers.OrderByDescending(u => u.FullName) : workers.OrderBy(u => u.FullName)
        };

        // A tie-breaker keeps the order stable between pages.
        return ordered.ThenBy(u => u.Id);
    }
}