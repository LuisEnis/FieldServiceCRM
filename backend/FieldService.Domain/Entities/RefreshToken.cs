using FieldService.Domain.Common;

namespace FieldService.Domain.Entities;

// Deliberately not a TenantEntity: it belongs to a user, and a refresh happens when the
// access token has expired, so no company is known yet. Only the hash is stored, never the token.
public class RefreshToken : BaseEntity
{
    public int UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsRevoked => RevokedAtUtc is not null;
    public bool IsExpired(DateTime nowUtc) => nowUtc >= ExpiresAtUtc;
}