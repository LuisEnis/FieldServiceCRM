namespace FieldService.Application.DTOs.Auth;

// What the identity layer tells the services about a verified user.
public record UserIdentityInfo(
    int Id,
    string FullName,
    string Email,
    int CompanyId,
    IReadOnlyList<string> Roles);