using RomaERP.Domain.Tenancy;
using Xunit;

namespace RomaERP.UnitTests;

public class FreeTrialWindowTests
{
    private static readonly DateTime Start = new(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FreeForSixMonths_ThenReadOnlyForFourteenDays_ThenLocked()
    {
        var until = FreeTrialWindow.EndsAt(Start);
        Assert.Equal(new DateTime(2027, 7, 10, 12, 0, 0, DateTimeKind.Utc), until);

        Assert.Equal(FreePhase.Free, FreeTrialWindow.PhaseOf(until, Start));
        Assert.Equal(FreePhase.Free, FreeTrialWindow.PhaseOf(until, until));
        Assert.Equal(FreePhase.ReadOnly, FreeTrialWindow.PhaseOf(until, until.AddMinutes(1)));
        Assert.Equal(FreePhase.ReadOnly, FreeTrialWindow.PhaseOf(until, until.AddDays(14)));
        Assert.Equal(FreePhase.Locked, FreeTrialWindow.PhaseOf(until, until.AddDays(14).AddMinutes(1)));
    }

    [Fact]
    public void ACompanyWithNoFreeEndDateIsNeverRestricted()
        => Assert.Equal(FreePhase.None, FreeTrialWindow.PhaseOf(null, Start.AddYears(5)));

    [Fact]
    public void DaysLeftCountsUpAndStopsAtZero()
    {
        var until = FreeTrialWindow.EndsAt(Start);
        Assert.Equal(30, FreeTrialWindow.DaysLeft(until, until.AddDays(-30)));
        Assert.Equal(1, FreeTrialWindow.DaysLeft(until, until.AddHours(-5)));
        Assert.Equal(0, FreeTrialWindow.DaysLeft(until, until.AddDays(3)));
    }
}
