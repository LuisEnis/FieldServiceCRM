namespace FieldService.Domain.Abstractions;

public interface ICurrentUser
{
    // The id of the logged-in user, read from the token; null when nobody is logged in.
    int? UserId { get; }

    bool IsInRole(string role);
}