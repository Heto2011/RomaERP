namespace RomaERP.Infrastructure.Assistant;

/// <summary>Daily AI-call caps per subscription plan and feature (the "balanced" preset): generous enough
/// that a legitimate heavy user never feels throttled during normal business use, while worst-case monthly
/// AI cost still stays comfortably below what each plan actually bills. Falls back to Essential's (lowest)
/// limits for a missing or unrecognized plan code — e.g. a trialing tenant with no subscription row yet —
/// so an unmatched tenant never defaults to the most generous cap.</summary>
internal static class AiUsagePlanLimits
{
    private static readonly Dictionary<string, (int BusinessQa, int ExpenseCapture)> ByPlanCode = new()
    {
        // Roma HR has no AI-heavy screens; the small daily numbers are only a burst guard under the monthly cap below.
        ["people"] = (10, 20),
        // Mini (Egypt entry plan): half of Essential.
        ["mini"] = (10, 40),
        ["essential"] = (20, 80),
        ["business"] = (50, 200),
        ["professional"] = (100, 400),
        ["enterprise"] = (300, 1000),
    };

    /// <summary>Calls per calendar month (both AI features together), sized so a customer who uses all of it costs us about
    /// 7.5% of what they pay (the same proportion on every plan) — at roughly one US cent per call. Enterprise is deliberately absent:
    /// it is sized by agreement with the first real customer of that size, so only the daily limits apply to it.</summary>
    private static readonly Dictionary<string, int> MonthlyCalls = new()
    {
        ["people"] = 200,
        ["mini"] = 100,
        ["essential"] = 300,
        ["business"] = 700,
        ["professional"] = 1300,
    };

    public static int? GetMonthly(string? planCode)
        => planCode is not null && MonthlyCalls.TryGetValue(planCode, out var calls) ? calls : null;

    /// <summary>The monthly allowance for a company on the launch offer: half of the plan's, so the discounted price still covers the worst-case AI cost
    /// (the allowance is sized to about 7.5% of the price paid). It goes back to the full allowance once the offer's invoices are over.</summary>
    public static int? GetMonthly(string? planCode, bool onLaunchOffer)
    {
        var calls = GetMonthly(planCode);
        return onLaunchOffer && calls is int c ? c / 2 : calls;
    }

    private static readonly (int BusinessQa, int ExpenseCapture) Fallback = ByPlanCode["essential"];

    public static int Get(string? planCode, string featureKey)
    {
        var limits = planCode is not null && ByPlanCode.TryGetValue(planCode, out var found) ? found : Fallback;
        return featureKey switch
        {
            "BusinessQa" => limits.BusinessQa,
            "ExpenseCapture" => limits.ExpenseCapture,
            _ => throw new ArgumentOutOfRangeException(nameof(featureKey), featureKey, "Unknown AI feature key.")
        };
    }
}
