using FieldService.Application.Common;
using FieldService.Application.DTOs.Admin;

namespace FieldService.Application.Interfaces.Repositories;

// Read-only summaries for the platform admin. It deliberately looks across all companies,
// but only counts things: it never returns a company's customers, tasks or notes.
// Like IWorkerRepository, it returns read models because the answers combine several tables.
// The platform company is never included.
public interface IAdminCompanyRepository
{
    Task<PagedResult<CompanyDto>> GetPagedAsync(
        CompanyQuery query, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Null if the company doesn't exist (or is the platform company).
    Task<CompanyDto?> GetByIdAsync(
        int id, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ManagerDto>> GetManagersAsync(
        int companyId, CancellationToken cancellationToken = default);
}