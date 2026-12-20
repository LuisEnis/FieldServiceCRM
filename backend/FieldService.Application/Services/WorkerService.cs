using FieldService.Application.Common;
using FieldService.Application.DTOs.Auth;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;

namespace FieldService.Application.Services;

public class WorkerService : IWorkerService
{
    private readonly IWorkerRepository _workers;
    private readonly ITaskRepository _tasks;
    private readonly ICompanyRepository _companies;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IIdentityService _identity;
    private readonly ITenantProvider _tenant;
    private readonly IUnitOfWork _unitOfWork;

    public WorkerService(
        IWorkerRepository workers,
        ITaskRepository tasks,
        ICompanyRepository companies,
        IRefreshTokenRepository refreshTokens,
        IIdentityService identity,
        ITenantProvider tenant,
        IUnitOfWork unitOfWork)
    {
        _workers = workers;
        _tasks = tasks;
        _companies = companies;
        _refreshTokens = refreshTokens;
        _identity = identity;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
    }

    // Always taken from the logged-in user's token, never from the request.
    private int CurrentCompanyId =>
        _tenant.CompanyId ?? throw new UnauthorizedException("No company found in the current session.");

    public Task<PagedResult<WorkerDto>> GetPagedAsync(
        WorkerQuery query, CancellationToken cancellationToken = default)
    {
        return _workers.GetPagedAsync(CurrentCompanyId, query, cancellationToken);
    }

    public Task<WorkerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return GetOrThrowAsync(CurrentCompanyId, id, cancellationToken);
    }

    public async Task<WorkerDto> CreateAsync(
        CreateWorkerRequest request, CancellationToken cancellationToken = default)
    {
        var companyId = CurrentCompanyId;

        // Only workers use up the plan's worker limit; coordinators are free.
        if (request.Role == TeamRole.Worker)
        {
            await EnsureWorkerCapacityAsync(companyId, cancellationToken);
        }

        var userId = await _identity.CreateUserAsync(
            companyId, request.FullName, request.Email, request.Password, RoleName(request.Role), cancellationToken);

        return await GetOrThrowAsync(companyId, userId, cancellationToken);
    }

    public async Task<WorkerDto> UpdateAsync(
        int id, UpdateWorkerRequest request, CancellationToken cancellationToken = default)
    {
        var companyId = CurrentCompanyId;

        // Confirms the person belongs to this company's team before anything is changed.
        var current = await GetOrThrowAsync(companyId, id, cancellationToken);
        var newRole = request.Role ?? current.Role;   // no role in the request means "keep it"
        var roleChanged = newRole != current.Role;

        if (roleChanged)
        {
            if (current.Role == TeamRole.Worker)
            {
                // Worker to coordinator: their open tasks would stay assigned to someone who no longer does field work.
                var open = await _tasks.CountOpenAssignedAsync(id, cancellationToken);
                if (open > 0)
                {
                    throw new ConflictException(
                        $"{current.FullName} still has {open} open {(open == 1 ? "task" : "tasks")}. " +
                        "Reassign them before changing the role.");
                }
            }
            else if (current.IsActive)
            {
                // Coordinator to worker: from now on they count toward the plan's worker limit.
                await EnsureWorkerCapacityAsync(companyId, cancellationToken);
            }
        }

        // The new name and the new role succeed together, or neither does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.UpdateFullNameAsync(id, request.FullName, cancellationToken);

        if (roleChanged)
        {
            await _identity.ChangeRoleAsync(id, RoleName(current.Role), RoleName(newRole), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return await GetOrThrowAsync(companyId, id, cancellationToken);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var worker = await GetOrThrowAsync(CurrentCompanyId, id, cancellationToken);

        if (!worker.IsActive)
        {
            return;   // already deactivated: nothing to do
        }

        // Both changes succeed or neither does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.SetActiveAsync(id, false, cancellationToken);
        await _refreshTokens.RevokeAllForUserAsync(id, cancellationToken);   // ends their sessions
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var companyId = CurrentCompanyId;
        var worker = await GetOrThrowAsync(companyId, id, cancellationToken);

        if (worker.IsActive)
        {
            return;   // already active: nothing to do
        }

        // Reactivating a worker counts toward the plan limit just like creating one. Coordinators don't.
        if (worker.Role == TeamRole.Worker)
        {
            await EnsureWorkerCapacityAsync(companyId, cancellationToken);
        }

        await _identity.SetActiveAsync(id, true, cancellationToken);
    }

    public async Task ResetPasswordAsync(
        int id, SetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        // Confirms the person belongs to this company's team before anything is changed.
        await GetOrThrowAsync(CurrentCompanyId, id, cancellationToken);

        // The new password and the ended sessions succeed together, or neither does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.ResetPasswordAsync(id, request.NewPassword, cancellationToken);
        await _refreshTokens.RevokeAllForUserAsync(id, cancellationToken);   // ends every session
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    // Also what a manager gets for another company's team member (or for a manager's id), because
    // the repository only returns the workers and coordinators of the current company.
    private async Task<WorkerDto> GetOrThrowAsync(int companyId, int workerId, CancellationToken cancellationToken)
    {
        return await _workers.GetByIdAsync(companyId, workerId, cancellationToken)
               ?? throw new NotFoundException("Worker", workerId);
    }

    private async Task EnsureWorkerCapacityAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _companies.GetByIdAsync(companyId, cancellationToken)
                      ?? throw new NotFoundException("Company", companyId);

        var limit = PlanLimits.MaxActiveWorkers(company.Plan);
        var active = await _workers.CountActiveAsync(companyId, cancellationToken);

        if (active >= limit)
        {
            throw new ConflictException(
                $"Your {company.Plan} plan allows {limit} active worker{(limit == 1 ? "" : "s")}. " +
                "Deactivate a worker or upgrade your plan.");
        }
    }

    private static string RoleName(TeamRole role) =>
        role == TeamRole.Coordinator ? Roles.Coordinator : Roles.Worker;
}