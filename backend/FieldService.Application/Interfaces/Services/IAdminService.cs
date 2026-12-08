using FieldService.Application.Common;
using FieldService.Application.DTOs.Admin;
using FieldService.Application.DTOs.Auth;

namespace FieldService.Application.Interfaces.Services;

public interface IAdminService
{
    Task<PagedResult<CompanyDto>> GetCompaniesAsync(CompanyQuery query, CancellationToken cancellationToken = default);
    Task<CompanyDto> GetCompanyAsync(int id, CancellationToken cancellationToken = default);

    // Creates the company and its first manager together, or neither.
    Task<CompanyDto> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default);

    Task<CompanyDto> UpdateCompanyAsync(int id, UpdateCompanyRequest request, CancellationToken cancellationToken = default);
    Task<CompanyDto> SetSubscriptionAsync(int id, SetSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<CompanyDto> ActivateAsync(int id, CancellationToken cancellationToken = default);
    Task<CompanyDto> DeactivateAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ManagerDto>> GetManagersAsync(int companyId, CancellationToken cancellationToken = default);
    Task ResetManagerPasswordAsync(int companyId, int managerId, SetPasswordRequest request, CancellationToken cancellationToken = default);
}