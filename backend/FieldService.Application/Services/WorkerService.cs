using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;
using FieldService.Application.DTOs.Auth;

namespace FieldService.Application.Services;

public class WorkerService : IWorkerService
{
    private readonly IWorkerRepository _workers;
    private readonly ICompanyRepository _companies;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IIdentityService _identity;
    private readonly ITenantProvider _tenant;
    private readonly IUnitOfWork _unitOfWork;

    public WorkerService(
        IWorkerRepository workers,
        ICompanyRepository companies,
        IRefreshTokenRepository refreshTokens,
        IIdentityService identity,
        ITenantProvider tenant,
        IUnitOfWork unitOfWork)
    {
        _workers = workers;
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

        await EnsureWorkerCapacityAsync(companyId, cancellationToken);

        var userId = await _identity.CreateUserAsync(
            companyId, request.FullName, request.Email, request.Password, Roles.Worker, cancellationToken);

        return await GetOrThrowAsync(companyId, userId, cancellationToken);
    }

    public async Task<WorkerDto> UpdateAsync(
        int id, UpdateWorkerRequest request, CancellationToken cancellationToken = default)
    {
        var companyId = CurrentCompanyId;

        // Confirms the worker belongs to this company before anything is changed.
        await GetOrThrowAsync(companyId, id, cancellationToken);

        await _identity.UpdateFullNameAsync(id, request.FullName, cancellationToken);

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

        // Reactivating counts toward the plan limit just like creating.
        await EnsureWorkerCapacityAsync(companyId, cancellationToken);

        await _identity.SetActiveAsync(id, true, cancellationToken);
    }

    public async Task ResetPasswordAsync(
    int id, SetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        // Confirms the worker belongs to this company, and really is a worker, before anything is changed.
        await GetOrThrowAsync(CurrentCompanyId, id, cancellationToken);

        // The new password and the ended sessions succeed together, or neither does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.ResetPasswordAsync(id, request.NewPassword, cancellationToken);
        await _refreshTokens.RevokeAllForUserAsync(id, cancellationToken);   // ends every session
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    // Also what a manager gets for another company's worker (or for a manager's id), because
    // the repository only returns Worker-role users of the current company.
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
}