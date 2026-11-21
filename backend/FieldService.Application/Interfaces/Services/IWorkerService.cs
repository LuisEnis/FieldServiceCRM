using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;

namespace FieldService.Application.Interfaces.Services;

public interface IWorkerService
{
    Task<PagedResult<WorkerDto>> GetPagedAsync(WorkerQuery query, CancellationToken cancellationToken = default);
    Task<WorkerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<WorkerDto> CreateAsync(CreateWorkerRequest request, CancellationToken cancellationToken = default);
    Task<WorkerDto> UpdateAsync(int id, UpdateWorkerRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(int id, CancellationToken cancellationToken = default);
    Task ActivateAsync(int id, CancellationToken cancellationToken = default);
}