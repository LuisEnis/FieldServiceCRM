namespace FieldService.Application.Interfaces.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // For flows that must succeed or fail as one unit (for example, registering a company).
    Task<IAppTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}