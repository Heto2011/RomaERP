using RomaERP.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Billing;
using RomaERP.Infrastructure.Persistence.Central;
using RomaERP.Infrastructure.Tenancy;
using Xunit;

namespace RomaERP.UnitTests;

public class SubscriptionBillingServiceTests
{
    private class StubRegistry : ITenantRegistry
    {
        public Task<Tenant?> FindByCompanyCodeAsync(string companyCode, CancellationToken ct = default) => Task.FromResult<Tenant?>(null);
        public string BuildConnectionString(string databaseName) => string.Empty;
    }

    /// <summary>Same service, but usage (branches/users) comes from the test instead of a real tenant database.</summary>
    private class TestableBillingService : SubscriptionBillingService
    {
        public TestableBillingService(CentralDbContext central, IConfiguration configuration)
            : base(central, new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
                new StubRegistry(), Array.Empty<RomaERP.Application.Common.Interfaces.IPaymentGatewayProvider>(), configuration) { }

        public int Branches { get; set; } = 1;
        public int Users { get; set; } = 1;
        public DateTime? LastLogin { get; set; }
        public int Records { get; set; }
        public bool ReadFails { get; set; }

        protected override Task<TenantActivation> ReadTenantActivationAsync(Tenant tenant, CancellationToken ct)
            => ReadFails ? throw new InvalidOperationException("db down")
                         : Task.FromResult(new TenantActivation(LastLogin, Records, 0, 0, 0, null, null, null));

        protected override Task<(int Branches, int Users)> CountTenantUsageAsync(Tenant tenant, CancellationToken ct)
            => Task.FromResult((Branches, Users));
    }

    private static CentralDbContext NewCentral()
        => new(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static IConfiguration Config(bool autoSuspend = false)
        => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Billing:AutoSuspendOverdue"] = autoSuspend.ToString(),
        }).Build();

    private static SubscriptionPlan Plan(string code, int branches, int users) => new()
    {
        Code = code, NameAr = code, NameEn = code, MonthlyBasePrice = 149, IncludedBranches = branches, IncludedUsers = users,
    };

    private static (Tenant Tenant, Subscription Sub) AddTenant(
        CentralDbContext central, SubscriptionPlan plan, Country country, SubscriptionStatus status, DateTime periodEnd, bool isDemo = false)
    {
        var tenant = new Tenant
        {
            CompanyCode = "t" + Guid.NewGuid().ToString("N")[..6], CompanyNameAr = "شركة", CompanyNameEn = "Co " + country,
            Country = country, DatabaseName = "db", IsDemo = isDemo, ExpiresAtUtc = isDemo ? periodEnd : null, IsActive = !isDemo,
        };
        var sub = new Subscription
        {
            TenantId = tenant.Id, PlanId = plan.Id, Status = status,
            CurrentPeriodStart = periodEnd.AddMonths(-1), CurrentPeriodEnd = periodEnd,
        };
        central.Tenants.Add(tenant);
        central.Subscriptions.Add(sub);
        central.SaveChanges();
        return (tenant, sub);
    }

    [Fact]
    public async Task ActivatePaid_TurnsAnExpiredTrialIntoAPermanentPayingTenant()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        // A Saudi trial that has already expired and been locked by the expiry sweep.
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(-2), isDemo: true);
        var service = new TestableBillingService(central, Config());

        var dto = await service.ActivatePaidAsync(tenant.Id, plan.Id, "TRF-1");

        var saved = await central.Tenants.SingleAsync();
        Assert.False(saved.IsDemo);                 // otherwise the expiry sweep would lock them again within hours
        Assert.Null(saved.ExpiresAtUtc);
        Assert.True(saved.IsActive);
        Assert.Equal(SubscriptionStatus.Active, dto.Status);

        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal(SubscriptionInvoiceStatus.Paid, invoice.Status);
        Assert.Equal("TRF-1", invoice.PaymentReference);
        Assert.Equal("SAR", invoice.Currency);
        Assert.Equal(99m, invoice.TotalAmount); // Essential launch price (first customers, first invoices)

        var sub = await central.Subscriptions.SingleAsync();
        Assert.True(sub.CurrentPeriodEnd > DateTime.UtcNow.AddDays(27));   // a full month is now paid for
    }

    [Fact]
    public async Task StartWithFreeMonths_ActivatesAtOnce_InvoicesNothing_AndBillsWhenTheFreeMonthsEnd()
    {
        var central = NewCentral();
        var plan = Plan("mini", 1, 5);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(5), isDemo: true);
        var service = new TestableBillingService(central, Config());

        var dto = await service.StartWithFreeMonthsAsync(tenant.Id, plan.Id, 3);

        Assert.Equal(SubscriptionStatus.Active, dto.Status);
        Assert.Empty(await central.SubscriptionInvoices.ToListAsync());          // nothing to pay yet
        var sub = await central.Subscriptions.SingleAsync();
        Assert.True(sub.CurrentPeriodEnd > DateTime.UtcNow.AddMonths(3).AddDays(-1));
        Assert.False((await central.Tenants.SingleAsync()).IsDemo);               // a customer now, so the trial sweep leaves it alone

        // Three months later the normal billing run invoices it.
        sub.CurrentPeriodEnd = DateTime.UtcNow.AddMinutes(-1);
        await central.SaveChangesAsync();
        await service.RunBillingCycleAsync();
        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal(499m, invoice.TotalAmount);
        await Assert.ThrowsAsync<ValidationAppException>(() => service.StartWithFreeMonthsAsync(tenant.Id, plan.Id, 0));
    }

    [Fact]
    public async Task IsDormantAndDeletable_OnlyForAnUnbilledCompanyOlderThanFifteenDaysWithNoRecentLogin()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(5), isDemo: true);
        var service = new TestableBillingService(central, Config());

        Assert.False(await service.IsDormantAndDeletableAsync(tenant.Id));              // created just now

        var row = await central.Tenants.SingleAsync();
        row.CreatedAtUtc = DateTime.UtcNow.AddDays(-20);
        await central.SaveChangesAsync();
        row.CreatedAtUtc = DateTime.UtcNow.AddDays(-20);                                // in case saving stamped it
        central.Entry(row).Property(t => t.CreatedAtUtc).IsModified = true;
        await central.SaveChangesAsync();
        Assert.True(await service.IsDormantAndDeletableAsync(tenant.Id));               // old, never logged in, nothing made

        service.LastLogin = DateTime.UtcNow.AddDays(-3);
        Assert.False(await service.IsDormantAndDeletableAsync(tenant.Id));              // someone logged in 3 days ago: in use
        service.LastLogin = DateTime.UtcNow.AddDays(-20);
        service.Records = 1;
        Assert.True(await service.IsDormantAndDeletableAsync(tenant.Id));               // a friend's test: made a record but nobody came back for 20 days
        service.LastLogin = null;
        service.Records = 0;

        service.ReadFails = true;
        Assert.False(await service.IsDormantAndDeletableAsync(tenant.Id));              // cannot read it: not safe
    }

    [Fact]
    public async Task FreePeriodEndsForGood_WhenTheCompanyMovesToAPaidPlan_ButNotToAFreeOne()
    {
        var central = NewCentral();
        var free = Plan("hrfree", int.MaxValue, 1);
        var paid = Plan("people", int.MaxValue, 25);
        var books = Plan("books", 1, 2);
        central.SubscriptionPlans.AddRange(free, paid, books);
        var (tenant, _) = AddTenant(central, free, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var row = await central.Tenants.SingleAsync();
        row.FreeUntilUtc = DateTime.UtcNow.AddMonths(6);
        await central.SaveChangesAsync();
        var service = new TestableBillingService(central, Config());

        await service.SetPlanAsync(tenant.Id, books.Id);
        Assert.NotNull((await central.Tenants.AsNoTracking().SingleAsync()).FreeUntilUtc);   // a free plan keeps the clock

        await service.SetPlanAsync(tenant.Id, paid.Id);
        Assert.Null((await central.Tenants.AsNoTracking().SingleAsync()).FreeUntilUtc);      // paying ends it, for good
    }

    [Fact]
    public async Task SetDiscount_GivesOneCompanyAPercentForSomeMonths_AndZeroClearsIt()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(5));
        var service = new TestableBillingService(central, Config());

        var dto = await service.SetDiscountAsync(tenant.Id, 20m, 3);
        Assert.Equal(20m, dto.DiscountPercent);
        Assert.Equal(3, dto.DiscountMonthsLeft);

        var cleared = await service.SetDiscountAsync(tenant.Id, 0m, 0);
        Assert.Equal(0m, cleared.DiscountPercent);
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SetDiscountAsync(tenant.Id, 120m, 3));
    }

    [Fact]
    public async Task ActivatePaid_EgyptianCustomerIsInvoicedInEgp_AtTheListPrice()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(-1), isDemo: true);
        var service = new TestableBillingService(central, Config());

        await service.ActivatePaidAsync(tenant.Id, plan.Id, null);

        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal("EGP", invoice.Currency);
        Assert.Equal(999m, invoice.TotalAmount);    // Egypt Essential list price; no launch discount on the ERP plans
    }

    [Fact]
    public async Task BillingCycle_NeverInvoicesAnExpiredTrial()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(-5), isDemo: true);
        var service = new TestableBillingService(central, Config());

        var result = await service.RunBillingCycleAsync();

        Assert.Equal(0, result.InvoicesGenerated);
        Assert.Empty(central.SubscriptionInvoices);
    }

    [Fact]
    public async Task BillingCycle_InvoicesADueActiveSubscriptionOnceAndAdvancesItsPeriod()
    {
        var central = NewCentral();
        var plan = Plan("business", 7, 25);
        central.SubscriptionPlans.Add(plan);
        AddTenant(central, plan, Country.UAE, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(-1));
        var service = new TestableBillingService(central, Config());

        var first = await service.RunBillingCycleAsync();
        var second = await service.RunBillingCycleAsync();   // the scheduled job runs several times a day

        Assert.Equal(1, first.InvoicesGenerated);
        Assert.Equal(0, second.InvoicesGenerated);
        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal("AED", invoice.Currency);
        Assert.Equal(195m, invoice.TotalAmount); // Business launch price 199 SAR x 0.98 (first customers, first invoices)
        Assert.Equal(SubscriptionInvoiceStatus.Pending, invoice.Status);
    }

    private static async Task<(CentralDbContext Central, TestableBillingService Service, Tenant Tenant)> OverdueSetupAsync(bool autoSuspend)
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, sub) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        central.SubscriptionInvoices.Add(new SubscriptionInvoice
        {
            TenantId = tenant.Id, SubscriptionId = sub.Id, PlanCode = "essential", PlanNameAr = "x", TotalAmount = 149, Currency = "SAR",
            Status = SubscriptionInvoiceStatus.Pending, DueDateUtc = DateTime.UtcNow.AddDays(-20),   // well past the 7-day grace period
        });
        await central.SaveChangesAsync();
        return (central, new TestableBillingService(central, Config(autoSuspend)), tenant);
    }

    [Fact]
    public async Task BillingCycle_ByDefault_OnlyWarnsAboutAnOverdueTenantAndNeverSuspendsIt()
    {
        var (central, service, _) = await OverdueSetupAsync(autoSuspend: false);

        var result = await service.RunBillingCycleAsync();

        Assert.Equal(0, result.Suspended);
        Assert.True((await central.Tenants.SingleAsync()).IsActive);
        Assert.Contains(result.Notes, n => n.Contains("متأخر"));
    }

    [Fact]
    public async Task BillingCycle_WhenAutoSuspendIsSwitchedOn_SuspendsTheOverdueTenant()
    {
        var (central, service, _) = await OverdueSetupAsync(autoSuspend: true);

        var result = await service.RunBillingCycleAsync();

        Assert.Equal(1, result.Suspended);
        Assert.False((await central.Tenants.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task TenantList_ReportsHowManyDaysAnInvoiceIsOverdue()
    {
        var (_, service, _) = await OverdueSetupAsync(autoSuspend: false);

        var list = await service.GetTenantSubscriptionsAsync();

        Assert.InRange(list.Single().OverdueDays, 19, 21);
    }

    [Fact]
    public async Task PeoplePlan_ChargesTheSameFortyNineEveryMonthInTheGulf()
    {
        var central = NewCentral();
        var plan = new SubscriptionPlan { Code = "people", NameAr = "روما إتش آر", NameEn = "Roma HR", MonthlyBasePrice = 99, IncludedBranches = int.MaxValue, IncludedUsers = 25 };
        central.SubscriptionPlans.Add(plan);
        var (_, sub) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(-1));
        var service = new TestableBillingService(central, Config()) { Branches = 4, Users = 20 };

        for (var i = 0; i < 4; i++)
        {
            await service.RunBillingCycleAsync();
            sub.CurrentPeriodEnd = DateTime.UtcNow.AddDays(-1); // make the next month due again
            await central.SaveChangesAsync();
        }

        var amounts = (await central.SubscriptionInvoices.OrderBy(i => i.CreatedAtUtc).ToListAsync()).Select(i => i.TotalAmount).ToList();
        Assert.Equal(new[] { 49m, 49m, 49m, 49m }, amounts);   // 49 SAR from the first invoice: the Gulf HR plan has no separate launch price
    }

    [Fact]
    public async Task PeoplePlan_ChargesPerEmployeeBeyondTwentyFiveAndNeverPerBranch()
    {
        var central = NewCentral();
        var plan = new SubscriptionPlan { Code = "people", NameAr = "x", NameEn = "x", MonthlyBasePrice = 99, IncludedBranches = int.MaxValue, IncludedUsers = 25 };
        central.SubscriptionPlans.Add(plan);
        var (_, sub) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(-1));
        // Push past the founding window so the list price applies.
        for (var i = 0; i < 3; i++)
            central.SubscriptionInvoices.Add(new SubscriptionInvoice
            {
                TenantId = sub.TenantId, SubscriptionId = sub.Id, PlanCode = "people", PlanNameAr = "x", TotalAmount = 49.99m,
                Currency = "SAR", Status = SubscriptionInvoiceStatus.Paid, DueDateUtc = DateTime.UtcNow.AddMonths(-3 + i),
            });
        await central.SaveChangesAsync();
        var service = new TestableBillingService(central, Config()) { Branches = 9, Users = 30 };

        await service.RunBillingCycleAsync();

        var latest = await central.SubscriptionInvoices.Where(i => i.Status == SubscriptionInvoiceStatus.Pending).SingleAsync();
        Assert.Equal(0, latest.ExtraBranches);
        Assert.Equal(5, latest.ExtraUsers);
        Assert.Equal(49m + 5 * 5m, latest.TotalAmount);
    }

    [Fact]
    public async Task PeopleOnlyTrial_IsMovedOntoTheHrPlanInsteadOfTheEntryErpTier()
    {
        var central = NewCentral();
        var essential = new SubscriptionPlan { Code = "essential", NameAr = "e", NameEn = "e", MonthlyBasePrice = 149, IncludedBranches = 3, IncludedUsers = 10, SortOrder = 1 };
        var people = new SubscriptionPlan { Code = "people", NameAr = "p", NameEn = "p", MonthlyBasePrice = 99, IncludedBranches = int.MaxValue, IncludedUsers = 25, SortOrder = 5 };
        central.SubscriptionPlans.AddRange(essential, people);
        var (tenant, _) = AddTenant(central, essential, Country.SaudiArabia, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(10), isDemo: true);
        tenant.ProductScope = ProductScope.PeopleOnly;
        await central.SaveChangesAsync();
        var service = new TestableBillingService(central, Config());

        var list = await service.GetTenantSubscriptionsAsync();

        Assert.Equal("people", list.Single().PlanCode);
    }

    [Fact]
    public async Task ActivatePaid_Annual_ChargesTenMonthsAndCoversTwelve()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(-1), isDemo: true);
        var service = new TestableBillingService(central, Config());

        var dto = await service.ActivatePaidAsync(tenant.Id, plan.Id, "TRF-ANNUAL", BillingPeriod.Annual);

        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal(1490m, invoice.TotalAmount); // 149 x 10
        Assert.Equal(SubscriptionInvoiceStatus.Paid, invoice.Status);
        Assert.Equal(BillingPeriod.Annual, dto.BillingPeriod);
        Assert.InRange((dto.CurrentPeriodEnd - dto.CurrentPeriodStart).TotalDays, 364, 366);
    }

    [Fact]
    public async Task ActivatePaid_Monthly_IsUnchanged()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Trialing, DateTime.UtcNow.AddDays(-1), isDemo: true);
        var service = new TestableBillingService(central, Config());

        var dto = await service.ActivatePaidAsync(tenant.Id, plan.Id, null);

        Assert.Equal(99m, (await central.SubscriptionInvoices.SingleAsync()).TotalAmount); // launch price
        Assert.Equal(BillingPeriod.Monthly, dto.BillingPeriod);
        Assert.InRange((dto.CurrentPeriodEnd - dto.CurrentPeriodStart).TotalDays, 27, 32);
    }

    [Fact]
    public async Task AnnualRenewal_BillsTenMonthsOfBaseAndOverage_AndAdvancesAYear_WithoutTheFoundingOffer()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (_, sub) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(-1));
        sub.BillingPeriod = BillingPeriod.Annual;
        await central.SaveChangesAsync();
        var service = new TestableBillingService(central, Config()) { Branches = 3, Users = 12 };

        await service.RunBillingCycleAsync();

        var invoice = await central.SubscriptionInvoices.SingleAsync();
        Assert.Equal(9990m + 2 * 100m * 10, invoice.TotalAmount); // EGP list 999 x10 (annual: 10 of 12 months), 2 extra users x100 x10
        var advanced = await central.Subscriptions.SingleAsync();
        Assert.InRange((advanced.CurrentPeriodEnd - advanced.CurrentPeriodStart).TotalDays, 364, 366);
    }

    [Fact]
    public async Task SetBillingPeriod_SwitchesTheNextRenewal()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        var dto = await service.SetBillingPeriodAsync(tenant.Id, BillingPeriod.Annual);

        Assert.Equal(BillingPeriod.Annual, dto.BillingPeriod);
    }

    [Fact]
    public async Task Dto_ExposesIncludedLimitsAndExtraPricesInTheTenantsCurrency()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        var (egypt, _) = AddTenant(central, plan, Country.Egypt, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        var dto = await service.SetBillingPeriodAsync(egypt.Id, BillingPeriod.Monthly);

        Assert.Equal(3, dto.IncludedBranches);
        Assert.Equal(10, dto.IncludedUsers);
        Assert.Equal("EGP", dto.Currency);
        Assert.Equal(200m, dto.ExtraBranchPrice);
        Assert.Equal(100m, dto.ExtraUserPrice);
    }

    [Fact]
    public async Task Dto_UnlimitedBranchesAreNull_AndCustomPlansAdvertiseNoOverage()
    {
        var central = NewCentral();
        var people = new SubscriptionPlan { Code = "people", NameAr = "x", NameEn = "x", MonthlyBasePrice = 99, IncludedBranches = int.MaxValue, IncludedUsers = 25 };
        central.SubscriptionPlans.Add(people);
        var (hr, _) = AddTenant(central, people, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var enterprise = Plan("enterprise", int.MaxValue, int.MaxValue);
        enterprise.IsCustomPricing = true;
        central.SubscriptionPlans.Add(enterprise);
        var (big, _) = AddTenant(central, enterprise, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        var hrDto = await service.SetBillingPeriodAsync(hr.Id, BillingPeriod.Monthly);
        Assert.Null(hrDto.IncludedBranches);
        Assert.Equal(25, hrDto.IncludedUsers);
        Assert.Equal(0m, hrDto.ExtraBranchPrice);
        Assert.Equal(5m, hrDto.ExtraUserPrice);

        var bigDto = await service.SetBillingPeriodAsync(big.Id, BillingPeriod.Monthly);
        Assert.Null(bigDto.IncludedUsers);
        Assert.Equal(0m, bigDto.ExtraUserPrice);
    }

    [Fact]
    public async Task Enterprise_RefusesAnnualBilling_AndIsNeverInvoicedAutomatically()
    {
        var central = NewCentral();
        var plan = Plan("enterprise", int.MaxValue, int.MaxValue);
        plan.IsCustomPricing = true;
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(-1));
        var service = new TestableBillingService(central, Config()) { Branches = 40, Users = 300 };

        await Assert.ThrowsAsync<ValidationAppException>(() => service.SetBillingPeriodAsync(tenant.Id, BillingPeriod.Annual));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.ActivatePaidAsync(tenant.Id, plan.Id, "ref", BillingPeriod.Annual));

        var result = await service.RunBillingCycleAsync();

        Assert.Equal(0, result.InvoicesGenerated);
        Assert.Empty(central.SubscriptionInvoices);
    }

    [Fact]
    public async Task Professional_KeepsTheAnnualDiscount()
    {
        var central = NewCentral();
        var plan = Plan("professional", 15, 50);
        central.SubscriptionPlans.Add(plan);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        var dto = await service.SetBillingPeriodAsync(tenant.Id, BillingPeriod.Annual);

        Assert.Equal(BillingPeriod.Annual, dto.BillingPeriod);
    }

    [Fact]
    public async Task AdminActions_AreWrittenToTheCompanyActivityTrail()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        var business = Plan("business", 7, 25);
        central.SubscriptionPlans.AddRange(plan, business);
        var (tenant, _) = AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        await service.SetPlanAsync(tenant.Id, business.Id);
        await service.SuspendAsync(tenant.Id);
        await service.ReactivateAsync(tenant.Id);

        var trail = await service.GetTenantActivityAsync(tenant.Id, 50);
        Assert.Equal(new[] { "Company reactivated", "Company suspended", "Plan changed" }, trail.Select(a => a.Action).ToArray());
        Assert.All(trail, a => Assert.Equal("system console", a.Actor));
    }

    [Fact]
    public async Task TenantList_CanBeSearchedAndPaged()
    {
        var central = NewCentral();
        var plan = Plan("essential", 3, 10);
        central.SubscriptionPlans.Add(plan);
        for (var i = 1; i <= 7; i++)
            AddTenant(central, plan, Country.SaudiArabia, SubscriptionStatus.Active, DateTime.UtcNow.AddDays(20));
        var service = new TestableBillingService(central, Config());

        var (page1, total) = await service.GetTenantSubscriptionsPageAsync(null, 1, 3);
        var (page3, _) = await service.GetTenantSubscriptionsPageAsync(null, 3, 3);
        var (none, noneTotal) = await service.GetTenantSubscriptionsPageAsync("no-such-company", 1, 3);

        Assert.Equal(7, total);
        Assert.Equal(3, page1.Count);
        Assert.Single(page3);
        Assert.Empty(none);
        Assert.Equal(0, noneTotal);
    }
}
