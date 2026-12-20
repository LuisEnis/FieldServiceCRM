using FieldService.Application.DTOs.Auth;

namespace FieldService.Application.Interfaces.Services;

public interface IIdentityService
{
    // Creates a user in the given company with one role and returns the new user's id.
    // Throws ConflictException if the email is taken, ValidationFailedException if the password is too weak.
    Task<int> CreateUserAsync(
        int companyId, string fullName, string email, string password, string role,
        CancellationToken cancellationToken = default);

    // Returns the user if the email and password are correct and the account is active; otherwise null.
    Task<UserIdentityInfo?> ValidateCredentialsAsync(
        string email, string password, CancellationToken cancellationToken = default);

    // Returns the user if the account exists, is active and is not locked out; otherwise null.
    // Used when refreshing a session, where no password is involved.
    Task<UserIdentityInfo?> GetActiveUserAsync(int userId, CancellationToken cancellationToken = default);

    // The callers (WorkerService) have already checked that the user belongs to the right company.
    // Throws NotFoundException if the user doesn't exist.
    Task UpdateFullNameAsync(int userId, string fullName, CancellationToken cancellationToken = default);
    Task SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken = default);

    // Checks the current password and sets the new one. A wrong current password counts toward lockout.
    // Throws ValidationFailedException for a wrong current password or a weak new one.
    Task ChangePasswordAsync(
        int userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    // Sets a new password without asking for the old one (for a forgotten password), and unlocks the account.
    // The callers (AdminService, WorkerService) have already checked that the user belongs to the right company.
    // Throws NotFoundException if the user doesn't exist, ValidationFailedException if the password is too weak.
    Task ResetPasswordAsync(int userId, string newPassword, CancellationToken cancellationToken = default);

    // Moves a user from one role to another. The callers have already checked the rules and the company.
    Task ChangeRoleAsync(int userId, string fromRole, string toRole, CancellationToken cancellationToken = default);
}