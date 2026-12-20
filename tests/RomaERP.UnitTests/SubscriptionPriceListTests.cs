using RomaERP.Domain.Tenancy;
using Xunit;

namespace RomaERP.UnitTests;

/// <summary>Pins the billing price list to the numbers published on marketing/roma-erp.html — if the page changes,
/// this fails until SubscriptionPriceList is updated to match.</summary>
public class SubscriptionPriceListTests
{
    [Theory]
    [InlineData("essential", "SAR", 149)]
    [InlineData("business", "SAR", 249)]
    [InlineData("professional", "SAR", 499)]
    [InlineData("mini", "EGP", 499)]
    [InlineData("essential", "EGP", 999)]
    [InlineData("business", "EGP", 2499)]
    [InlineData("professional", "EGP", 4499)]
    [InlineData("essential", "GBP", 49)]
    [InlineData("business", "GBP", 99)]
    [InlineData("professional", "GBP", 179)]
    public void PublishedBasePrices(string plan, string currency, int expected)
        => Assert.Equal(expected, SubscriptionPriceList.Find(plan, currency)!.Base);

    [Fact]
    public void EgyptPlansHaveNoLaunchDiscount_AndRomaHrIs399With20PerExtraEmployee()
    {
        foreach (var plan in new[] { "mini", "essential", "business", "professional" })
            Assert.Equal(0, SubscriptionPriceList.Find(plan, "EGP")!.FoundingBase);
        var hr = SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, "EGP")!;
        Assert.Equal(399, hr.Base);
        Assert.Equal(0, hr.FoundingBase);
        Assert.Equal(20, hr.ExtraUser);
    }

    [Theory]
    [InlineData("mini", 1, 5, 0, 0)]                      // Mini: nothing beyond what it includes
    [InlineData("essential", 3, 10, 1, 4)]                // 40% of what it includes: +1 branch, +4 users (14 users in total)
    [InlineData("business", 7, 25, 3, 10)]
    [InlineData("professional", 15, 50, 6, 20)]
    public void EgyptExtrasCap_IsZeroForMini_AndFortyPercentForTheOthers(string plan, int branches, int users, int maxBranches, int maxUsers)
        => Assert.Equal((maxBranches, maxUsers), SubscriptionPriceList.EgyptExtrasCap(plan, branches, users));

    [Fact]
    public void EgyptExtrasCap_DoesNotApplyToRomaHrOrEnterprise()
    {
        Assert.Null(SubscriptionPriceList.EgyptExtrasCap(SubscriptionPriceList.PeoplePlanCode, int.MaxValue, 25));
        Assert.Null(SubscriptionPriceList.EgyptExtrasCap("enterprise", int.MaxValue, int.MaxValue));
    }

    [Fact]
    public void GulfHasTheLaunchOffer_EgyptAndUkDoNot()
    {
        // Gulf (SAR and the pegged currencies): launch price below the list price, in every ERP tier.
        foreach (var (plan, founding) in new[] { ("essential", 99m), ("business", 199m), ("professional", 399m) })
        {
            var sar = SubscriptionPriceList.Find(plan, "SAR")!;
            Assert.Equal(founding, sar.FoundingBase);
            Assert.True(sar.FoundingBase < sar.Base);
            foreach (var cur in new[] { "AED", "QAR", "KWD", "BHD", "OMR" })
                Assert.True(SubscriptionPriceList.Find(plan, cur)!.FoundingBase > 0, cur + " " + plan);
            Assert.Equal(0, SubscriptionPriceList.Find(plan, "GBP")!.FoundingBase);
            Assert.Equal(0, SubscriptionPriceList.Find(plan, "EGP")!.FoundingBase);
        }
        Assert.Equal(0, SubscriptionPriceList.Find("enterprise", "SAR")!.FoundingBase);
    }

    [Theory]
    [InlineData(Country.Egypt, "EGP")]
    [InlineData(Country.SaudiArabia, "SAR")]
    [InlineData(Country.UAE, "AED")]
    [InlineData(Country.Bahrain, "BHD")]
    [InlineData(Country.Oman, "OMR")]
    [InlineData(Country.Qatar, "QAR")]
    [InlineData(Country.Kuwait, "KWD")]
    [InlineData(Country.UnitedKingdom, "GBP")]
    [InlineData(Country.Guernsey, "GBP")]
    public void EveryCountryIsBilledInItsOwnCurrency(Country country, string currency)
    {
        Assert.Equal(currency, SubscriptionPriceList.CurrencyFor(country));
        // ...and that currency has a price for every plan, so no country can fall through to a missing price.
        foreach (var plan in new[] { "essential", "business", "professional", "enterprise" })
            Assert.NotNull(SubscriptionPriceList.Find(plan, currency));
    }

    /// <summary>The pegged Gulf currencies must equal what the public page displays (SAR list x rate, rounded).</summary>
    [Theory]
    [InlineData("AED", "essential", 146)]
    [InlineData("AED", "business", 244)]
    [InlineData("AED", "professional", 489)]
    [InlineData("QAR", "essential", 145)]
    [InlineData("QAR", "business", 242)]
    [InlineData("QAR", "professional", 484)]
    [InlineData("KWD", "essential", 12.2)]
    [InlineData("KWD", "business", 20.4)]
    [InlineData("KWD", "professional", 40.9)]
    [InlineData("BHD", "essential", 14.9)]
    [InlineData("BHD", "business", 24.9)]
    [InlineData("BHD", "professional", 49.9)]
    [InlineData("OMR", "essential", 15.3)]
    [InlineData("OMR", "business", 25.5)]
    [InlineData("OMR", "professional", 51.1)]
    public void GulfPricesMatchThePublicPage(string currency, string plan, double expected)
        => Assert.Equal((decimal)expected, SubscriptionPriceList.Find(plan, currency)!.Base);

    [Theory]
    [InlineData("SAR", 2)]
    [InlineData("EGP", 0)]
    [InlineData("GBP", 2)]
    [InlineData("AED", 0)]
    [InlineData("QAR", 0)]
    [InlineData("KWD", 1)]
    [InlineData("BHD", 1)]
    [InlineData("OMR", 1)]
    public void InvoiceDecimalsPerCurrency(string currency, int decimals)
        => Assert.Equal(decimals, SubscriptionPriceList.DecimalsFor(currency));

    /// <summary>The standalone HR plan: SAR 49 in the Gulf (no separate launch price there), no branch overage, and a price in
    /// every billing currency. Egypt and the UK keep their own prices and launch offers.</summary>
    [Fact]
    public void PeoplePlanPricesMatchTheHrPage()
    {
        var sar = SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, "SAR")!;
        Assert.Equal(49m, sar.Base);
        Assert.Equal(0m, sar.FoundingBase);
        Assert.Equal(0m, sar.ExtraBranch);
        foreach (var currency in new[] { "SAR", "EGP", "GBP", "AED", "QAR", "KWD", "BHD", "OMR" })
            Assert.NotNull(SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, currency));
        Assert.Equal(399m, SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, "EGP")!.Base);
        Assert.Equal(48m, SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, "AED")!.Base);   // 49 x 0.98
    }

    /// <summary>The paid Roma POS plan: 49 SAR in the Gulf (and the pegged currencies), 249 EGP in Egypt, £29 in the UK.</summary>
    [Fact]
    public void PaidPosPlanIsPricedInEgyptTheGulfAndTheUk()
    {
        Assert.Equal(49m, SubscriptionPriceList.Find(SubscriptionPriceList.PosPlusPlanCode, "SAR")!.Base);
        Assert.Equal(48m, SubscriptionPriceList.Find(SubscriptionPriceList.PosPlusPlanCode, "AED")!.Base);
        Assert.Equal(249m, SubscriptionPriceList.Find(SubscriptionPriceList.PosPlusPlanCode, "EGP")!.Base);
        Assert.Equal(29m, SubscriptionPriceList.Find(SubscriptionPriceList.PosPlusPlanCode, "GBP")!.Base);
        Assert.Equal(29m, SubscriptionPriceList.Find(SubscriptionPriceList.PeoplePlanCode, "GBP")!.Base);
    }

    [Fact]
    public void UnknownPlanHasNoPrice() => Assert.Null(SubscriptionPriceList.Find("nope", "SAR"));

    [Fact]
    public void Enterprise_HasNoPublishedPriceAndNoAutomaticDiscounts()
    {
        Assert.False(SubscriptionPriceList.SupportsAnnual("enterprise"));
        foreach (var currency in new[] { "SAR", "EGP", "GBP", "AED" })
        {
            var p = SubscriptionPriceList.Find("enterprise", currency)!;
            Assert.Equal(0m, p.Base);
            Assert.Equal(0m, p.FoundingBase);
        }
    }

    [Theory]
    [InlineData("people")]
    [InlineData("essential")]
    [InlineData("business")]
    [InlineData("professional")]
    public void FirstThreeErpPlansAndHrKeepTheAnnualDiscount(string plan)
        => Assert.True(SubscriptionPriceList.SupportsAnnual(plan));
}
