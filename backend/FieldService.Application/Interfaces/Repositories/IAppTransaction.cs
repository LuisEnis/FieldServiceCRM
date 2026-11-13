namespace FieldService.Application.Interfaces.Repositories;

// Disposing without committing rolls the transaction back.
public interface IAppTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}