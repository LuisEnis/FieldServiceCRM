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
}