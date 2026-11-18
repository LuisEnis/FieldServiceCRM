using FieldService.Application.Common;
using FieldService.Application.DTOs.Customers;
using FieldService.Domain.Entities;

namespace FieldService.Application.Interfaces.Repositories;

public interface ICustomerRepository
{
    // Paging, sorting and filtering all happen in SQL, never in memory.
    Task<PagedResult<Customer>> GetPagedAsync(CustomerQuery query, CancellationToken cancellationToken = default);

    // Returns a tracked entity: the service changes its properties and IUnitOfWork saves them,
    // so there is no separate Update method. Returns null for other companies' customers too.
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Stages the customer for insertion; nothing is saved until IUnitOfWork.SaveChangesAsync.
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
}