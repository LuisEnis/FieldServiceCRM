using FieldService.Domain.Entities;

namespace FieldService.Application.Interfaces.Repositories;

public interface ICompanyRepository
{
    Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Stages the company for insertion; nothing is saved until IUnitOfWork.SaveChangesAsync.
    Task AddAsync(Company company, CancellationToken cancellationToken = default);
}