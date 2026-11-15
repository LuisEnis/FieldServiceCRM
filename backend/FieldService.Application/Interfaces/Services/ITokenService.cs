using FieldService.Application.DTOs.Auth;

namespace FieldService.Application.Interfaces.Services;

public interface ITokenService
{
    TokenResult CreateAccessToken(int userId, string email, string fullName, int companyId, IEnumerable<string> roles);

    RefreshTokenResult CreateRefreshToken();

    string HashRefreshToken(string token);
}