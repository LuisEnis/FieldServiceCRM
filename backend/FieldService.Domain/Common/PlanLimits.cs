using FieldService.Domain.Enums;

namespace FieldService.Domain.Common;

public static class PlanLimits
{
    // Change these when you decide your pricing tiers.
    public static int MaxActiveWorkers(PlanType plan) => plan switch
    {
        PlanType.Solo => 1,
        PlanType.Team => int.MaxValue,
        _ => 1   // an unknown plan gets the strictest limit
    };
}