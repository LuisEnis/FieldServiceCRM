using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Auth;

// Used by both /refresh and /logout.
public class RefreshTokenRequest
{
    [Required, MaxLength(200)]
    public string RefreshToken { get; set; } = string.Empty;
}