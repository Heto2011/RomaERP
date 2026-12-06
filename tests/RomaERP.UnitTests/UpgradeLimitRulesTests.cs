using RomaERP.Application.Common;
using RomaERP.Application.Common.Interfaces;
using Xunit;

namespace RomaERP.UnitTests;

public class UpgradeLimitRulesTests
{
    private static PlanUsageDto Usage(int incBranches, int usedBranches, int incUsers, int usedUsers, int incEmployees = 0, int usedEmployees = 0)
        => new(incEmployees > 0, "x", "x", incBranches, 0, usedBranches, incUsers, 0, usedUsers, true, 0, 0, incEmployees, usedEmployees);

    [Fact]
    public void FreeHr_NewCompany_ShowsNoWarning_BecauseItsOneLoginIsTheLimit()
        => Assert.Empty(UpgradeLimitRules.Reached(Usage(0, 0, 1, 1, 10, 0)));

    [Fact]
    public void FreeHr_ShowsEmployeesWhenTheTenthIsAdded()
    {
        var r = Assert.Single(UpgradeLimitRules.Reached(Usage(0, 0, 1, 1, 10, 10)));
        Assert.Equal(("employees", 10, 10), (r.Kind, r.Used, r.Limit));
    }

    [Fact]
    public void FreePos_NewCompany_ShowsNoWarning_ForItsOneBranch()
        => Assert.Empty(UpgradeLimitRules.Reached(Usage(1, 1, 2, 1)));

    [Fact]
    public void FreePos_ShowsUsersWhenTheCashierIsAdded()
    {
        var r = Assert.Single(UpgradeLimitRules.Reached(Usage(1, 1, 2, 2)));
        Assert.Equal("users", r.Kind);
    }

    [Fact]
    public void NoUsage_ShowsNothing() => Assert.Empty(UpgradeLimitRules.Reached(null));
}
