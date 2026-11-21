namespace FieldService.Application.DTOs.Workers;

public enum WorkerStatusFilter
{
    Active = 1,     // default: deactivated workers are hidden
    Inactive = 2,
    All = 3
}