using Microsoft.EntityFrameworkCore;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Billing;
using RomaERP.Infrastructure.Persistence.Central;
using Xunit;

namespace RomaERP.UnitTests;

public class LaunchOfferTests
{
    private static CentralDbContext NewCentral() =>
        new(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData(Country.SaudiArabia, true)]
    [InlineData(Country.UAE, true)]
    [InlineData(Country.Egypt, false)]
    [InlineData(Country.UnitedKingdom, false)]
    public async Task ErpLaunchOfferIsForTheGulfOnly(Country country, bool expected)
    {
        var central = NewCentral();
        var tenant = new Tenant { CompanyCode = "x", CompanyNameAr = "x", CompanyNameEn = "x", Country = country };
        var sub = new Subscription { TenantId = tenant.Id, PlanId = Guid.NewGuid(), Status = SubscriptionStatus.Active };
        central.Tenants.Add(tenant);
        central.Subscriptions.Add(sub);
        await central.SaveChangesAsync();

        Assert.Equal(expected, await FoundingOffer.AppliesAsync(central, sub, tenant, "essential", CancellationToken.None));
    }

    [Fact]
    public async Task OfferEndsAfterTheFirstThreeInvoices()
    {
        var central = NewCentral();
        var tenant = new Tenant { CompanyCode = "x", CompanyNameAr = "x", CompanyNameEn = "x", Country = Country.SaudiArabia };
        var sub = new Subscription { TenantId = tenant.Id, PlanId = Guid.NewGuid(), Status = SubscriptionStatus.Active };
        central.Tenants.Add(tenant);
        central.Subscriptions.Add(sub);
        for (var i = 0; i < SubscriptionPriceList.FoundingInvoiceCount; i++)
            central.SubscriptionInvoices.Add(new SubscriptionInvoice { TenantId = tenant.Id, SubscriptionId = sub.Id, PlanCode = "essential", Status = SubscriptionInvoiceStatus.Paid });
        await central.SaveChangesAsync();

        Assert.False(await FoundingOffer.AppliesAsync(central, sub, tenant, "essential", CancellationToken.None));
    }
}
