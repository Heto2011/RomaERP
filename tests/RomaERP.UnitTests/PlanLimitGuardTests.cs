using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Domain.Inventory;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Billing;
using RomaERP.Infrastructure.Persistence;
using RomaERP.Infrastructure.Persistence.Central;
using Xunit;

namespace RomaERP.UnitTests;

public class PlanLimitGuardTests
{
    private class FakeTenant : ITenantContext
    {
        public Guid TenantId { get; init; } = Guid.NewGuid();
        public string CompanyCode => "t";
        public string ConnectionString => "";
        public Country Country { get; init; } = Country.SaudiArabia;
        public ProductScope ProductScope { get; init; } = ProductScope.Full;
        public bool IsResolved => true;
    }

    private static (PlanLimitGuard Guard, ApplicationDbContext Db) Build(string provider, int includedBranches, bool custom = false, ProductScope scope = ProductScope.Full, int extraBranchesPaid = 0, Country country = Country.SaudiArabia, string planCode = "essential")
    {
        var central = new CentralDbContext(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var tenant = new FakeTenant { ProductScope = scope, Country = country };
        var plan = new SubscriptionPlan { Code = planCode, NameAr = "الأساسية", NameEn = "Essential", MonthlyBasePrice = 149, IncludedBranches = includedBranches, IncludedUsers = 10, IsCustomPricing = custom };
        central.SubscriptionPlans.Add(plan);
        central.Subscriptions.Add(new Subscription { TenantId = tenant.TenantId, PlanId = plan.Id, Status = SubscriptionStatus.Active, PaymentProvider = provider, ExtraBranchesPaid = extraBranchesPaid });
        central.SaveChanges();
        return (new PlanLimitGuard(central, tenant, db, null!), db);
    }

    private static void AddBranches(ApplicationDbContext db, int count)
    {
        for (var i = 0; i < count; i++)
            db.Warehouses.Add(new Warehouse { Code = "W" + i, NameAr = "ف" + i, NameEn = "B" + i, IsActive = true });
        db.SaveChanges();
    }

    private static (PlanLimitGuard Guard, ApplicationDbContext Db) BuildFree(ProductScope scope)
    {
        var central = new CentralDbContext(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return (new PlanLimitGuard(central, new FakeTenant { ProductScope = scope }, db, null!), db);
    }

    [Fact]
    public async Task FreeBooksLimitMessage_PointsToTheConnectedFullSuiteAndItsPrice()
    {
        var central = new CentralDbContext(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        central.SubscriptionPlans.Add(new SubscriptionPlan { Code = "essential", NameAr = "الأساسية", NameEn = "Essential", MonthlyBasePrice = 149, IncludedBranches = 3, IncludedUsers = 10 });
        central.SaveChanges();
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var guard = new PlanLimitGuard(central, new FakeTenant { ProductScope = ProductScope.BooksOnly }, db, null!);
        AddBranches(db, 1);

        var ex = await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync());

        Assert.Contains("Essential", ex.Message);
        Assert.Contains("3 فرع", ex.Message);
        Assert.Contains("149", ex.Message);
        Assert.Contains("SAR", ex.Message);
    }

    [Fact]
    public async Task FreePos_IsLimitedEvenBeforeItsSubscriptionRowExists()
    {
        // A brand-new company has no subscription row until billing is first looked at; the limits must hold from its first login.
        var central = new CentralDbContext(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var tenant = new FakeTenant { ProductScope = ProductScope.PosOnly };
        central.Tenants.Add(new Tenant { Id = tenant.TenantId, CompanyCode = "x", CompanyNameAr = "x", CompanyNameEn = "x", Country = Country.SaudiArabia, ProductScope = ProductScope.PosOnly });
        central.SaveChanges();
        var guard = new PlanLimitGuard(central, tenant, db, null!);
        AddBranches(db, 1);

        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync());
    }

    [Theory]
    [InlineData("mini", 25)]
    [InlineData("essential", 100)]
    [InlineData("professional", 500)]
    public async Task FullPlans_CapActiveEmployees_EvenWhenBilledByInvoice(string code, int cap)
    {
        var (guard, db) = Build("Manual", 1, planCode: code, country: Country.Egypt);
        for (var i = 0; i < cap; i++)
            db.Employees.Add(new RomaERP.Domain.HR.Employee { EmployeeCode = "E" + i, FullNameAr = "م" + i, FullNameEn = "E" + i, EmploymentStatus = RomaERP.Domain.HR.EmploymentStatus.Active });
        db.SaveChanges();
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddEmployeeAsync());
    }

    [Fact]
    public void PosPlus_IsPricedInEgyptAt249_WithNoExtras()
    {
        Assert.Equal(249m, SubscriptionPriceList.Find(SubscriptionPriceList.PosPlusPlanCode, SubscriptionPriceList.Egp)!.Base);
        Assert.Equal((0, 0), SubscriptionPriceList.EgyptExtrasCap(SubscriptionPriceList.PosPlusPlanCode, 1, 4));
        Assert.Equal(4, SubscriptionPriceList.PosPlusIncludedUsers);
    }

    [Fact]
    public async Task EnterprisePlan_IsNotCappedOnEmployees()
    {
        var (guard, db) = Build("Manual", 1, planCode: "enterprise");
        for (var i = 0; i < 30; i++)
            db.Employees.Add(new RomaERP.Domain.HR.Employee { EmployeeCode = "E" + i, FullNameAr = "م", FullNameEn = "E", EmploymentStatus = RomaERP.Domain.HR.EmploymentStatus.Active });
        db.SaveChanges();
        await guard.EnsureCanAddEmployeeAsync();
    }

    [Fact]
    public async Task FreeBooks_IsHeldToOneBranch_ButInvoicesAreNotCapped()
    {
        var (guard, db) = BuildFree(ProductScope.BooksOnly);

        await guard.EnsureCanAddBranchAsync();
        AddBranches(db, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync());

        // An invoice costs us next to nothing, so the free plan puts no monthly cap on them (the cap is one constant away).
        Assert.Equal(0, SubscriptionPriceList.BooksMonthlyInvoiceLimit);
        for (var i = 0; i < 250; i++) db.SalesInvoices.Add(new RomaERP.Domain.Sales.SalesInvoice { InvoiceNumber = "S" + i });
        db.SaveChanges();
        await guard.EnsureCanCreateInvoiceAsync();
    }

    [Fact]
    public async Task CardPaidCompany_IsBlockedAtItsPlanBranchLimit()
    {
        var (guard, db) = Build("LemonSqueezy", includedBranches: 3);
        AddBranches(db, 2);
        await guard.EnsureCanAddBranchAsync(); // the 3rd is still inside the plan

        AddBranches(db, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync()); // a 4th is not
    }

    [Theory]
    [InlineData("Manual")]
    public async Task InvoicePaidCompany_IsNeverBlocked_ItsExtrasAreBilledInstead(string provider)
    {
        var (guard, db) = Build(provider, includedBranches: 1);
        AddBranches(db, 5);

        await guard.EnsureCanAddBranchAsync();
    }

    [Fact]
    public async Task NegotiatedPlanAndRomaHr_AreNeverBlocked()
    {
        var (custom, db1) = Build("LemonSqueezy", includedBranches: 1, custom: true);
        AddBranches(db1, 5);
        await custom.EnsureCanAddBranchAsync();

        var (hr, db2) = Build("LemonSqueezy", includedBranches: 1, scope: ProductScope.PeopleOnly);
        AddBranches(db2, 5);
        await hr.EnsureCanAddBranchAsync();
    }

    [Fact]
    public async Task PaidExtras_RaiseTheLimit()
    {
        var (guard, db) = Build("LemonSqueezy", includedBranches: 3, extraBranchesPaid: 2);
        AddBranches(db, 4);
        await guard.EnsureCanAddBranchAsync(); // 3 included + 2 paid = 5, the 5th is allowed

        AddBranches(db, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync());
    }

    [Fact]
    public async Task EgyptEssential_AllowsOneExtraBranch_ThenAsksToMoveUp()
    {
        var (guard, db) = Build("Manual", includedBranches: 3, country: Country.Egypt);
        AddBranches(db, 3);
        await guard.EnsureCanAddBranchAsync(); // the 4th (+1 extra) is allowed

        AddBranches(db, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync()); // a 5th is not
    }

    [Fact]
    public async Task EgyptMini_HasNoExtras()
    {
        var (guard, db) = Build("Manual", includedBranches: 1, country: Country.Egypt, planCode: "mini");
        await guard.EnsureCanAddBranchAsync(); // the first branch is included

        AddBranches(db, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => guard.EnsureCanAddBranchAsync());
    }

    [Fact]
    public async Task OtherCountries_AreNotCappedByTheEgyptRule()
    {
        var (gulf, db1) = Build("Manual", includedBranches: 3, country: Country.SaudiArabia);
        AddBranches(db1, 9);
        await gulf.EnsureCanAddBranchAsync();
    }
}

public class ActivationStatusTests
{
    private static readonly DateTime Now = new(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(null, 0, "NeverStarted")]
    [InlineData(0, 0, "LoggedInOnly")]      // logged in a day ago, made nothing
    [InlineData(1, 5, "Active")]            // logged in yesterday and has invoices
    [InlineData(30, 5, "Idle")]             // has records but no login for a month
    public void AnAccountIsClassifiedByWhatItDid(int? daysSinceLogin, int records, string expected)
        => Assert.Equal(expected, RomaERP.Infrastructure.Billing.SubscriptionBillingService.ClassifyActivation(daysSinceLogin is null ? null : Now.AddDays(-daysSinceLogin.Value), records, Now));
}
