using FieldService.Application.DTOs.Auth;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;

namespace FieldService.Application.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly ICompanyRepository _companies;
    private readonly IIdentityService _identity;
    private readonly ITokenService _tokens;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        ICompanyRepository companies,
        IIdentityService identity,
        ITokenService tokens,
        IUnitOfWork unitOfWork)
    {
        _companies = companies;
        _identity = identity;
        _tokens = tokens;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResponse> RegisterCompanyAsync(
        RegisterCompanyRequest request, CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim();

        // If anything below throws, the transaction is disposed without a commit and rolls back,
        // so a failed registration never leaves an empty company behind.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var company = new Company
        {
            Name = request.CompanyName.Trim(),
            Plan = PlanType.Solo   // never taken from the request; plan changes are done by the platform owner
        };
        await _companies.AddAsync(company, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);   // generates company.Id

        var userId = await _identity.CreateUserAsync(
            company.Id, fullName, email, request.Password, Roles.Manager, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return BuildResponse(userId, fullName, email, company, new[] { Roles.Manager });
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _identity.ValidateCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (user is null)
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var company = await _companies.GetByIdAsync(user.CompanyId, cancellationToken);
        if (company is null || !company.IsActive)
        {
            throw new UnauthorizedException("This company account is not active.");
        }

        return BuildResponse(user.Id, user.FullName, user.Email, company, user.Roles);
    }

    private AuthResponse BuildResponse(
        int userId, string fullName, string email, Company company, IReadOnlyList<string> roles)
    {
        var token = _tokens.CreateAccessToken(userId, email, fullName, company.Id, roles);

        return new AuthResponse
        {
            AccessToken = token.AccessToken,
            ExpiresAtUtc = token.ExpiresAtUtc,
            User = new AuthUserDto
            {
                Id = userId,
                FullName = fullName,
                Email = email,
                CompanyId = company.Id,
                CompanyName = company.Name,
                Roles = roles
            }
        };
    }
}