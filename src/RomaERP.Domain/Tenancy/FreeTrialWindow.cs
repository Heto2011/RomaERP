namespace RomaERP.Domain.Tenancy;

public enum FreePhase
{
    /// <summary>No free period applies (a paid company, or Roma Accounting which is free for good).</summary>
    None = 0,
    /// <summary>Inside the free period.</summary>
    Free = 1,
    /// <summary>The free period ended: the company can still look at and export its data, but cannot add or change anything.</summary>
    ReadOnly = 2,
    /// <summary>The read-only weeks ended: the company is locked until it subscribes. Nothing is ever deleted.</summary>
    Locked = 3,
}

/// <summary>The life of a free Roma HR or Roma POS company: 6 months free, then 14 days read-only, then locked. Its data is kept the whole time
/// and the company comes back the moment it pays. Roma Accounting is not part of this: it stays free for good.</summary>
public static class FreeTrialWindow
{
    public const int FreeMonths = 6;
    public const int ReadOnlyDays = 14;

    public static DateTime EndsAt(DateTime createdUtc) => createdUtc.AddMonths(FreeMonths);

    public static FreePhase PhaseOf(DateTime? freeUntilUtc, DateTime nowUtc)
    {
        if (freeUntilUtc is not { } until) return FreePhase.None;
        if (nowUtc <= until) return FreePhase.Free;
        return nowUtc <= until.AddDays(ReadOnlyDays) ? FreePhase.ReadOnly : FreePhase.Locked;
    }

    public static int DaysLeft(DateTime freeUntilUtc, DateTime nowUtc) => Math.Max(0, (int)Math.Ceiling((freeUntilUtc - nowUtc).TotalDays));
}
