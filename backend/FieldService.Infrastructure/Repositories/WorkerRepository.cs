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
    private readonly AppDbContext _db;

    public WorkerRepository(AppDbContext db)
    {
        _db = db;
    }

    // Translated to SQL as part of the query, so only these columns are read from the database.
    // The role comes from a small subquery: a coordinator has the Coordinator role, everyone else on the team is a worker.
    private Expression<Func<ApplicationUser, WorkerDto>> ToDto => u => new WorkerDto
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? string.Empty,
        IsActive = u.IsActive,
        Role = _db.UserRoles.Any(ur =>
            ur.UserId == u.Id &&
            _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Coordinator))
            ? TeamRole.Coordinator
            : TeamRole.Worker
    };

    public async Task<PagedResult<WorkerDto>> GetPagedAsync(
        int companyId, WorkerQuery query, CancellationToken cancellationToken = default)
    {
        var team = TeamOf(companyId);

        team = query.Status switch
        {
            WorkerStatusFilter.Inactive => team.Where(u => !u.IsActive),
            WorkerStatusFilter.All => team,
            _ => team.Where(u => u.IsActive)
        };

        if (query.Role is not null)
        {
            var roleName = query.Role == TeamRole.Coordinator ? Roles.Coordinator : Roles.Worker;

            team = team.Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == roleName)));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            team = team.Where(u =>
                u.FullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var totalCount = await team.CountAsync(cancellationToken);

        team = ApplySorting(team, query);

        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);

        var items = await team
            .Skip(skip)
            .Take(query.PageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkerDto>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<WorkerDto?> GetByIdAsync(
        int companyId, int workerId, CancellationToken cancellationToken = default)
    {
        return TeamOf(companyId)
            .Where(u => u.Id == workerId)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Only workers count toward the plan's limit, so coordinators are not included here.
    public Task<int> CountActiveAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.IsActive)
            .Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Worker)))
            .CountAsync(cancellationToken);
    }

    // The company filter AND the role check live here, in one place: users of this company who are workers or coordinators.
    // Managers and the admin are excluded, so they never show up in the team list or can be touched through it.
    private IQueryable<ApplicationUser> TeamOf(int companyId)
    {
        return _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId)
            .Where(u => _db.UserRoles.Any(ur =>
                ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId &&
                    (r.Name == Roles.Worker || r.Name == Roles.Coordinator))));
    }

    private IQueryable<ApplicationUser> ApplySorting(IQueryable<ApplicationUser> team, WorkerQuery query)
    {
        var descending = query.SortDirection == SortDirection.Desc;

        // Only these names are accepted from the client; anything else falls back to sorting by name.
        IOrderedQueryable<ApplicationUser> ordered = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "email" => descending ? team.OrderByDescending(u => u.Email) : team.OrderBy(u => u.Email),
            "role" => descending
                ? team.OrderByDescending(u => _db.UserRoles.Any(ur =>
                    ur.UserId == u.Id &&
                    _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Coordinator)))
                : team.OrderBy(u => _db.UserRoles.Any(ur =>
                    ur.UserId == u.Id &&
                    _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Coordinator))),
            _ => descending ? team.OrderByDescending(u => u.FullName) : team.OrderBy(u => u.FullName)
        };

        // A tie-breaker keeps the order stable between pages.
        return ordered.ThenBy(u => u.Id);
    }
}