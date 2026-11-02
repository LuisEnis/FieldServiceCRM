using FieldService.Domain.Common;
using FieldService.Domain.Enums;

namespace FieldService.Domain.Entities;

public class Company : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public PlanType Plan { get; set; } = PlanType.Solo;
    public bool IsActive { get; set; } = true;
}