using FieldService.Domain.Entities;

namespace FieldService.Application.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    // Stages the token; nothing is saved until IUnitOfWork.SaveChangesAsync.
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    // Stages the revocation of every still-active token the user has.
    Task RevokeAllForUserAsync(int userId, CancellationToken cancellationToken = default);
}