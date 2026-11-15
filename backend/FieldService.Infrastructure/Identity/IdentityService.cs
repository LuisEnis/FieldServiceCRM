using FieldService.Application.DTOs.Auth;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Services;
using Microsoft.AspNetCore.Identity;

namespace FieldService.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<int> CreateUserAsync(
        int companyId, string fullName, string email, string password, string role,
        CancellationToken cancellationToken = default)
    {
        var cleanEmail = email.Trim();

        if (await _userManager.FindByEmailAsync(cleanEmail) is not null)
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = cleanEmail,
            Email = cleanEmail,
            FullName = fullName.Trim(),
            CompanyId = companyId,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw ToException(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw ToException(roleResult);
        }

        return user.Id;
    }

    public async Task<UserIdentityInfo?> ValidateCredentialsAsync(
        string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());

        // Same null for every failure, so callers can't tell which part was wrong.
        if (user is null || !user.IsActive || await _userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);   // counts toward lockout
            return null;
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        var roles = await _userManager.GetRolesAsync(user);

        return new UserIdentityInfo(user.Id, user.FullName, user.Email!, user.CompanyId, roles.ToList());
    }

    public async Task<UserIdentityInfo?> GetActiveUserAsync(
        int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null || !user.IsActive || await _userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new UserIdentityInfo(user.Id, user.FullName, user.Email!, user.CompanyId, roles.ToList());
    }

    private static Exception ToException(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return new ConflictException("A user with this email already exists.");
        }

        var errors = result.Errors
            .GroupBy(e => e.Code.StartsWith("Password") ? "password"
                        : e.Code.Contains("Email") ? "email"
                        : "user")
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new ValidationFailedException(errors);
    }
}