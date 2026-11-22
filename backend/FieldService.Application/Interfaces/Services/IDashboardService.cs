using FieldService.Application.DTOs.Dashboard;

namespace FieldService.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<ManagerDashboardDto> GetManagerDashboardAsync(CancellationToken cancellationToken = default);

    // Always about the logged-in worker's own tasks; there is no worker id parameter on purpose.
    Task<WorkerDashboardDto> GetWorkerDashboardAsync(CancellationToken cancellationToken = default);
}