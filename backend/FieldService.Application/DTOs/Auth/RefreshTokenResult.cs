namespace FieldService.Application.DTOs.Auth;

// Token is the raw value sent to the client once; TokenHash is what we store.
public record RefreshTokenResult(string Token, string TokenHash, DateTime ExpiresAtUtc);