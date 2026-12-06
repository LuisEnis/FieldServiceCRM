using FieldService.Domain.Common;
using FieldService.Domain.Enums;

namespace FieldService.Domain.Entities;

public class Company : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public PlanType Plan { get; set; } = PlanType.Solo;

    // The admin's manual switch: false blocks everyone in the company, whatever the dates say.
    public bool IsActive { get; set; } = true;

    // The last moment the company may use the app. Null means no end date (demos, the platform company).
    public DateTime? SubscriptionEndsAtUtc { get; set; }

    // The special company that only holds the admin account. Hidden from lists and never blocked.
    public bool IsPlatform { get; set; }

    // The single rule for "may this company's people use the app right now?".
    public bool HasAccess(DateTime nowUtc) =>
        IsActive && (IsPlatform || SubscriptionEndsAtUtc is null || SubscriptionEndsAtUtc > nowUtc);
}