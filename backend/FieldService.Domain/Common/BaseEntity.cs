namespace FieldService.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public abstract class TenantEntity : BaseEntity
{
    public int CompanyId { get; set; }
}