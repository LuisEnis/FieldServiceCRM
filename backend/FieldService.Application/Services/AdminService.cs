using FieldService.Application.Common;
using FieldService.Application.DTOs.Admin;
using FieldService.Application.DTOs.Auth;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Abstractions;
using FieldService.Domain.Common;
using FieldService.Domain.Entities;

namespace FieldService.Application.Services;

public class AdminService : IAdminService
{
    private readonly IAdminCompanyRepository _read;
    private readonly ICompanyRepository _companies;
    private readonly IWorkerRepository _workers;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IIdentityService _identity;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(
        IAdminCompanyRepository read,
        ICompanyRepository companies,
        IWorkerRepository workers,
        IRefreshTokenRepository refreshTokens,
        IIdentityService identity,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _read = read;
        _companies = companies;
        _workers = workers;
        _refreshTokens = refreshTokens;
        _identity = identity;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    // ---------- Reading ----------

    public Task<PagedResult<CompanyDto>> GetCompaniesAsync(
        CompanyQuery query, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        return _read.GetPagedAsync(query, DateTime.UtcNow, cancellationToken);
    }

    public Task<CompanyDto> GetCompanyAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        return GetDtoAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ManagerDto>> GetManagersAsync(
        int companyId, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        await GetDtoAsync(companyId, cancellationToken);   // makes sure the company exists

        return await _read.GetManagersAsync(companyId, cancellationToken);
    }

    // ---------- Changes ----------

    public async Task<CompanyDto> CreateCompanyAsync(
        CreateCompanyRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();

        var name = request.CompanyName.Trim();
        if (name.Length == 0)
        {
            throw Invalid("companyName", "The company name is required.");
        }

        var endsAt = ToUtc(request.SubscriptionEndsAtUtc);
        if (endsAt is not null && endsAt <= DateTime.UtcNow)
        {
            throw Invalid("subscriptionEndsAtUtc", "The end date must be in the future.");
        }

        // The company and its first manager are created together, or neither is.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var company = new Company
        {
            Name = name,
            Plan = request.Plan,
            SubscriptionEndsAtUtc = endsAt
        };
        await _companies.AddAsync(company, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);   // generates company.Id

        await _identity.CreateUserAsync(
            company.Id,
            request.ManagerFullName,
            request.ManagerEmail,
            request.ManagerPassword,
            Roles.Manager,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetDtoAsync(company.Id, cancellationToken);
    }

    public async Task<CompanyDto> UpdateCompanyAsync(
        int id, UpdateCompanyRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var company = await GetEditableCompanyAsync(id, cancellationToken);

        var name = request.Name.Trim();
        if (name.Length == 0)
        {
            throw Invalid("name", "The company name is required.");
        }

        if (company.Plan != request.Plan)
        {
            // A smaller plan can't leave a company with more active workers than it allows.
            var limit = PlanLimits.MaxActiveWorkers(request.Plan);
            var active = await _workers.CountActiveAsync(company.Id, cancellationToken);

            if (active > limit)
            {
                throw new ConflictException(
                    $"This company has {active} active workers, but the {request.Plan} plan allows {limit}. " +
                    "Ask the manager to deactivate workers first.");
            }
        }

        company.Name = name;
        company.Plan = request.Plan;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(id, cancellationToken);
    }

    public async Task<CompanyDto> SetSubscriptionAsync(
        int id, SetSubscriptionRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var company = await GetEditableCompanyAsync(id, cancellationToken);

        // A date in the past is allowed on purpose: it ends the subscription right away.
        company.SubscriptionEndsAtUtc = ToUtc(request.EndsAtUtc);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(id, cancellationToken);
    }

    public Task<CompanyDto> ActivateAsync(int id, CancellationToken cancellationToken = default)
        => SetActiveAsync(id, true, cancellationToken);

    public Task<CompanyDto> DeactivateAsync(int id, CancellationToken cancellationToken = default)
        => SetActiveAsync(id, false, cancellationToken);

    public async Task ResetManagerPasswordAsync(
        int companyId, int managerId, SetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        await GetDtoAsync(companyId, cancellationToken);   // makes sure the company exists

        // Only a manager of this very company can be reset: a wrong id looks like "not found".
        var managers = await _read.GetManagersAsync(companyId, cancellationToken);
        if (managers.All(manager => manager.Id != managerId))
        {
            throw new NotFoundException("Manager", managerId);
        }

        // The new password and the ended sessions succeed together, or neither does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.ResetPasswordAsync(managerId, request.NewPassword, cancellationToken);
        await _refreshTokens.RevokeAllForUserAsync(managerId, cancellationToken);   // ends every session
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    // ---------- Helpers ----------

    private async Task<CompanyDto> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken)
    {
        EnsureAdmin();
        var company = await GetEditableCompanyAsync(id, cancellationToken);

        company.IsActive = isActive;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(id, cancellationToken);
    }

    // Second layer of protection: the controller also restricts these endpoints to the Admin role.
    private void EnsureAdmin()
    {
        if (!_currentUser.IsInRole(Roles.Admin))
        {
            throw new ForbiddenException("Only the platform admin can do this.");
        }
    }

    private async Task<CompanyDto> GetDtoAsync(int id, CancellationToken cancellationToken)
    {
        return await _read.GetByIdAsync(id, DateTime.UtcNow, cancellationToken)
               ?? throw new NotFoundException("Company", id);
    }

    // The tracked company, for making changes. The platform company can't be edited, so it looks like "not found".
    private async Task<Company> GetEditableCompanyAsync(int id, CancellationToken cancellationToken)
    {
        var company = await _companies.GetByIdAsync(id, cancellationToken);

        if (company is null || company.IsPlatform)
        {
            throw new NotFoundException("Company", id);
        }

        return company;
    }

    private static ValidationFailedException Invalid(string field, string message)
        => new(new Dictionary<string, string[]> { [field] = new[] { message } });

    // Whatever the client sent (UTC, local or unspecified), what is stored is always UTC.
    private static DateTime? ToUtc(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }
}