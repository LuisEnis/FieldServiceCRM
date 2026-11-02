using FieldService.Domain.Common;

namespace FieldService.Domain.Entities;

public class Customer : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? City { get; set; }
    public string? Notes { get; set; }
    public bool IsArchived { get; set; }

    public ICollection<ServiceTask> Tasks { get; set; } = new List<ServiceTask>();
}