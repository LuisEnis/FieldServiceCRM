using FieldService.Application.DTOs.Auth;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using FieldService.Domain.Entities;
using FieldService.Domain.Enums;
using FieldService.Domain.Abstractions;

namespace FieldService.Application.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";
    private const string SessionExpiredMessage = "Your session has expired. Please log in again.";

    private readonly ICompanyRepository _companies;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IIdentityService _identity;
    private readonly ITokenService _tokens;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        ICompanyRepository companies,
        IRefreshTokenRepository refreshTokens,
        IIdentityService identity,
        ITokenService tokens,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _companies = companies;
        _refreshTokens = refreshTokens;
        _identity = identity;
        _tokens = tokens;
        _currentUser = currentUser;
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

        var (response, _) = await IssueTokensAsync(
            userId, fullName, email, company, new[] { Roles.Manager }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return response;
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

        var (response, _) = await IssueTokensAsync(
            user.Id, user.FullName, user.Email, company, user.Roles, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var hash = _tokens.HashRefreshToken(request.RefreshToken.Trim());
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);

        if (stored is null)
        {
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        if (stored.IsRevoked)
        {
            // A token that was already rotated and then shows up again may have been stolen:
            // end every session of this user. A token revoked by logout is just rejected.
            if (stored.ReplacedByTokenHash is not null)
            {
                await _refreshTokens.RevokeAllForUserAsync(stored.UserId, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            throw new UnauthorizedException(SessionExpiredMessage);
        }

        if (stored.IsExpired(DateTime.UtcNow))
        {
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        // Checked on every refresh, so deactivated users and locked accounts can't renew.
        var user = await _identity.GetActiveUserAsync(stored.UserId, cancellationToken);
        var company = user is null
            ? null
            : await _companies.GetByIdAsync(user.CompanyId, cancellationToken);

        if (user is null || company is null || !company.IsActive)
        {
            stored.RevokedAtUtc = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException(SessionExpiredMessage);
        }

        // Rotation: the old token dies, a new one is issued.
        var (response, newHash) = await IssueTokensAsync(
            user.Id, user.FullName, user.Email, company, user.Roles, cancellationToken);

        stored.RevokedAtUtc = DateTime.UtcNow;
        stored.ReplacedByTokenHash = newHash;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task LogoutAsync(
        RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var hash = _tokens.HashRefreshToken(request.RefreshToken.Trim());
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);

        // Logging out twice, or with an unknown token, is not an error.
        if (stored is null || stored.IsRevoked)
        {
            return;
        }

        stored.RevokedAtUtc = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthResponse> ChangePasswordAsync(
    ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId
                     ?? throw new UnauthorizedException("You must be logged in to change your password.");

        // The password change, the ended sessions and the new tokens all succeed or none does.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        await _identity.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, cancellationToken);

        var user = await _identity.GetActiveUserAsync(userId, cancellationToken)
                   ?? throw new UnauthorizedException(SessionExpiredMessage);

        var company = await _companies.GetByIdAsync(user.CompanyId, cancellationToken);
        if (company is null || !company.IsActive)
        {
            throw new UnauthorizedException("This company account is not active.");
        }

        // Ends every existing session of this user, on every device...
        await _refreshTokens.RevokeAllForUserAsync(userId, cancellationToken);

        // ...then issues fresh tokens so the device making this request stays logged in.
        var (response, _) = await IssueTokensAsync(
            user.Id, user.FullName, user.Email, company, user.Roles, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    // Creates the access token and a new refresh token (staged, not yet saved: the caller saves).
    private async Task<(AuthResponse Response, string RefreshTokenHash)> IssueTokensAsync(
        int userId, string fullName, string email, Company company,
        IReadOnlyList<string> roles, CancellationToken cancellationToken)
    {
        var access = _tokens.CreateAccessToken(userId, email, fullName, company.Id, roles);
        var refresh = _tokens.CreateRefreshToken();

        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = userId,
            TokenHash = refresh.TokenHash,
            ExpiresAtUtc = refresh.ExpiresAtUtc
        }, cancellationToken);

        var response = new AuthResponse
        {
            AccessToken = access.AccessToken,
            ExpiresAtUtc = access.ExpiresAtUtc,
            RefreshToken = refresh.Token,
            RefreshTokenExpiresAtUtc = refresh.ExpiresAtUtc,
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

        return (response, refresh.TokenHash);
    }
}