using Microsoft.EntityFrameworkCore;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Persistence.Central;

namespace RomaERP.Infrastructure.Billing;

/// <summary>Launch offers: the first <see cref="SubscriptionPriceList.FoundingCustomerLimit"/> subscriptions to be invoiced pay the
/// founding price for their first <see cref="SubscriptionPriceList.FoundingInvoiceCount"/> invoices. For the ERP tiers it is open to
/// the Gulf currencies (SAR and the pegged ones; Egypt and the UK have their own lists with no offer); for ROMA People (HR) it is open
/// to any country. One place, so billing and the AI allowance agree on who is on the offer.</summary>
public static class FoundingOffer
{
    public static async Task<bool> AppliesAsync(CentralDbContext central, Subscription subscription, Tenant tenant, string planCode, CancellationToken ct)
    {
        IQueryable<RomaERP.Domain.Tenancy.SubscriptionInvoice> cohort;
        if (planCode == SubscriptionPriceList.PeoplePlanCode)
        {
            cohort = central.SubscriptionInvoices.Where(i => i.PlanCode == SubscriptionPriceList.PeoplePlanCode);
        }
        else
        {
            if (IsOutsideGulfOffer(tenant.Country)) return false;
            var gulfTenantIds = central.Tenants
                .Where(t => t.Country != Country.Egypt && t.Country != Country.UnitedKingdom && t.Country != Country.Guernsey)
                .Select(t => t.Id);
            cohort = central.SubscriptionInvoices.Where(i => gulfTenantIds.Contains(i.TenantId));
        }

        var firstInvoices = await cohort
            .Where(i => i.Status != SubscriptionInvoiceStatus.Cancelled)
            .GroupBy(i => i.SubscriptionId)
            .Select(g => new { SubscriptionId = g.Key, First = g.Min(i => i.CreatedAtUtc), Count = g.Count() })
            .ToListAsync(ct);

        var mine = firstInvoices.FirstOrDefault(x => x.SubscriptionId == subscription.Id);
        if (mine is null) return firstInvoices.Count < SubscriptionPriceList.FoundingCustomerLimit;

        var ahead = firstInvoices.Count(x => x.First < mine.First);
        return ahead < SubscriptionPriceList.FoundingCustomerLimit && mine.Count < SubscriptionPriceList.FoundingInvoiceCount;
    }

    private static bool IsOutsideGulfOffer(Country c) => c is Country.Egypt or Country.UnitedKingdom or Country.Guernsey;
}
