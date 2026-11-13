namespace FieldService.Application.DTOs.Auth;

public record TokenResult(string AccessToken, DateTime ExpiresAtUtc);