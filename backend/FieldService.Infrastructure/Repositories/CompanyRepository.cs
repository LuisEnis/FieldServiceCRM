using FieldService.Application.Interfaces.Repositories;
using FieldService.Domain.Entities;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class CompanyRepository : ICompanyRepository
{
    private readonly AppDbContext _db;

    public CompanyRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Company?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.Companies.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task AddAsync(Company company, CancellationToken cancellationToken = default)
    {
        await _db.Companies.AddAsync(company, cancellationToken);
    }
}