using FieldService.Application.Common;
using FieldService.Application.DTOs.Workers;

namespace FieldService.Application.Interfaces.Repositories;

// Read-only, and a deliberate exception to "repositories return entities": the user entity (ApplicationUser)
// lives in Infrastructure because it inherits from Identity, and Application can't see it,
// so this repository projects straight to WorkerDto.
// Users have no automatic tenant filter, so every method filters by companyId explicitly.
public interface IWorkerRepository
{
    Task<PagedResult<WorkerDto>> GetPagedAsync(
        int companyId, WorkerQuery query, CancellationToken cancellationToken = default);

    // Returns null if the user doesn't exist, belongs to another company, or isn't a Worker.
    Task<WorkerDto?> GetByIdAsync(
        int companyId, int workerId, CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(int companyId, CancellationToken cancellationToken = default);
}