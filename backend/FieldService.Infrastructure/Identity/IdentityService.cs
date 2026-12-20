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

    public async Task UpdateFullNameAsync(
    int userId, string fullName, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("Worker", userId);

        user.FullName = fullName.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw ToException(result);
        }
    }

    public async Task SetActiveAsync(
        int userId, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("Worker", userId);

        user.IsActive = isActive;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw ToException(result);
        }
    }

    public async Task ChangePasswordAsync(
    int userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("User", userId);

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new BusinessRuleException("Too many failed attempts. Please try again later.");
        }

        if (!await _userManager.CheckPasswordAsync(user, currentPassword))
        {
            await _userManager.AccessFailedAsync(user);   // counts toward lockout
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["currentPassword"] = new[] { "The current password is incorrect." }
            });
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        if (currentPassword == newPassword)
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["newPassword"] = new[] { "The new password must be different from the current one." }
            });
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            throw ToException(result);
        }
    }

    public async Task ResetPasswordAsync(
    int userId, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("User", userId);

        // The one-time code is created and used right here, and never sent to anyone.
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
        {
            throw ToException(result);
        }

        // Someone who forgot a password has often also been locked out by wrong guesses: unlock the account.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
    }

    public async Task ChangeRoleAsync(
    int userId, string fromRole, string toRole, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("User", userId);

        var removed = await _userManager.RemoveFromRoleAsync(user, fromRole);
        if (!removed.Succeeded)
        {
            throw ToException(removed);
        }

        var added = await _userManager.AddToRoleAsync(user, toRole);
        if (!added.Succeeded)
        {
            throw ToException(added);
        }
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