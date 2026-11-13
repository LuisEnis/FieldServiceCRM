using FieldService.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace FieldService.Infrastructure.Persistence;

// Wraps EF Core's transaction so the Application layer never has to reference EF Core.
internal sealed class EfAppTransaction : IAppTransaction
{
    private readonly IDbContextTransaction _transaction;

    public EfAppTransaction(IDbContextTransaction transaction)
    {
        _transaction = transaction;
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
        => _transaction.CommitAsync(cancellationToken);

    public Task RollbackAsync(CancellationToken cancellationToken = default)
        => _transaction.RollbackAsync(cancellationToken);

    public ValueTask DisposeAsync() => _transaction.DisposeAsync();
}