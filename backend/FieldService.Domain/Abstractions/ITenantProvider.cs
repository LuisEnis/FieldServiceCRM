namespace FieldService.Domain.Abstractions;

public interface ITenantProvider
{
    int? CompanyId { get; }
}