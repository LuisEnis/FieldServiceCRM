using FieldService.Application.Common;
using FieldService.Application.DTOs.Customers;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Entities;

namespace FieldService.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(ICustomerRepository customers, IUnitOfWork unitOfWork)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CustomerDto>> GetPagedAsync(
        CustomerQuery query, CancellationToken cancellationToken = default)
    {
        var page = await _customers.GetPagedAsync(query, cancellationToken);
        return page.Map(ToDto);
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await GetOrThrowAsync(id, cancellationToken);
        return ToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(
        CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Email = NullIfEmpty(request.Email),
            Phone = request.Phone.Trim(),
            Address = request.Address.Trim(),
            City = NullIfEmpty(request.City),
            Notes = NullIfEmpty(request.Notes)
            // CompanyId is stamped by AppDbContext.SaveChangesAsync from the logged-in user's token.
        };

        await _customers.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(
        int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await GetOrThrowAsync(id, cancellationToken);

        if (customer.IsArchived)
        {
            throw new BusinessRuleException("This customer is archived. Restore the customer before editing.");
        }

        customer.Name = request.Name.Trim();
        customer.Email = NullIfEmpty(request.Email);
        customer.Phone = request.Phone.Trim();
        customer.Address = request.Address.Trim();
        customer.City = NullIfEmpty(request.City);
        customer.Notes = NullIfEmpty(request.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToDto(customer);
    }

    public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await GetOrThrowAsync(id, cancellationToken);

        if (customer.IsArchived)
        {
            return;   // already archived: nothing to do
        }

        customer.IsArchived = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await GetOrThrowAsync(id, cancellationToken);

        if (!customer.IsArchived)
        {
            return;   // already active: nothing to do
        }

        customer.IsArchived = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // Also what a user gets for another company's customer, because the tenant filter hides it.
    private async Task<Customer> GetOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _customers.GetByIdAsync(id, cancellationToken)
               ?? throw new NotFoundException("Customer", id);
    }

    private static CustomerDto ToDto(Customer customer) => new()
    {
        Id = customer.Id,
        Name = customer.Name,
        Email = customer.Email,
        Phone = customer.Phone,
        Address = customer.Address,
        City = customer.City,
        Notes = customer.Notes,
        IsArchived = customer.IsArchived,
        CreatedAtUtc = customer.CreatedAtUtc
    };

    // Turns "" or "   " into null, so empty form fields don't end up as blank strings in the database.
    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}