using System.ComponentModel.DataAnnotations;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.Admin;

public class UpdateCompanyRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(PlanType))]
    public PlanType Plan { get; set; }
}