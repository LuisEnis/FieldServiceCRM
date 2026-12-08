using System.ComponentModel.DataAnnotations;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.Admin;

public class CreateCompanyRequest
{
    [Required, MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [EnumDataType(typeof(PlanType))]
    public PlanType Plan { get; set; } = PlanType.Solo;

    // The last moment the company may use the app. Empty means no end date.
    public DateTime? SubscriptionEndsAtUtc { get; set; }

    [Required, MaxLength(150)]
    public string ManagerFullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string ManagerEmail { get; set; } = string.Empty;

    // The manager is asked to change it after the first sign-in.
    [Required, MinLength(8), MaxLength(100)]
    public string ManagerPassword { get; set; } = string.Empty;
}