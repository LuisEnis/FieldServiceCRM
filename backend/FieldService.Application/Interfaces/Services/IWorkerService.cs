using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;
using FieldService.Application.DTOs.Auth;

namespace FieldService.Application.Interfaces.Services;

public interface IWorkerService
{
    Task<PagedResult<WorkerDto>> GetPagedAsync(WorkerQuery query, CancellationToken cancellationToken = default);
    Task<WorkerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<WorkerDto> CreateAsync(CreateWorkerRequest request, CancellationToken cancellationToken = default);
    Task<WorkerDto> UpdateAsync(int id, UpdateWorkerRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(int id, CancellationToken cancellationToken = default);
    Task ActivateAsync(int id, CancellationToken cancellationToken = default);

    // For a forgotten password: sets a new one, ends the worker's sessions and unlocks the account.
    Task ResetPasswordAsync(int id, SetPasswordRequest request, CancellationToken cancellationToken = default);
}