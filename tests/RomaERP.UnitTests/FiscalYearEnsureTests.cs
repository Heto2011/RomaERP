using Microsoft.EntityFrameworkCore;
using RomaERP.Infrastructure.Persistence.Seed;
using Xunit;

namespace RomaERP.UnitTests;

public class FiscalYearEnsureTests
{
    [Fact]
    public async Task AddsTheNextYearOnce_AndNeverTouchesAYearThatAlreadyExists()
    {
        var (ctx, _, _, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var thisYear = DateTime.UtcNow.Year;

        Assert.False(await TenantBaselineSeeder.EnsureFiscalYearAsync(ctx, thisYear));       // already there
        Assert.True(await TenantBaselineSeeder.EnsureFiscalYearAsync(ctx, thisYear + 1));    // created
        Assert.False(await TenantBaselineSeeder.EnsureFiscalYearAsync(ctx, thisYear + 1));   // and not created twice

        var next = await ctx.FiscalYears.Include(y => y.Periods).SingleAsync(y => y.StartDate.Year == thisYear + 1);
        Assert.Equal(12, next.Periods.Count);
        Assert.All(next.Periods, p => Assert.False(p.IsClosed));
        Assert.Equal(new DateTime(thisYear + 1, 12, 31), next.EndDate);
        Assert.Contains(next.Periods, p => p.StartDate <= new DateTime(thisYear + 1, 1, 15) && p.EndDate >= new DateTime(thisYear + 1, 1, 15));
    }
}
