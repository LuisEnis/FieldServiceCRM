using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.Admin;

public class CompanyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public PlanType Plan { get; set; }
    public CompanyStatus Status { get; set; }
    public bool IsActive { get; set; }
    public DateTime? SubscriptionEndsAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    // Usage numbers only, never contents.
    public int ManagerCount { get; set; }
    public int ActiveWorkerCount { get; set; }
    public int CustomerCount { get; set; }
    public int OpenTaskCount { get; set; }   // New and in progress
}