namespace RomaERP.Domain.Tenancy;

/// <summary>The price a plan bills in one currency: the monthly base plus that currency's own per-extra-branch /
/// per-extra-user overage. EGP and GBP are independent price lists, not conversions of the SAR one.</summary>
public record PlanPriceSet(string Currency, decimal Base, decimal FoundingBase, decimal ExtraBranch, decimal ExtraUser);

/// <summary>Mirrors the tier prices on the public marketing page (marketing/roma-erp.html: TIERS[] and
/// INDEPENDENT_PRICING) — keep both in sync if either changes. <c>FoundingBase</c> is the launch price
/// (zero = no founding offer for that tier/currency); see <see cref="FoundingCustomerLimit"/>.</summary>
public static class SubscriptionPriceList
{
    /// <summary>Egypt founding offer: first 15 customers, first 3 monthly invoices at <c>FoundingBase</c>.</summary>
    public const int FoundingCustomerLimit = 15;
    public const int FoundingInvoiceCount = 3;

    /// <summary>Plan code of the standalone ROMA People (HR) product — mirrors marketing/roma-hr.html.</summary>
    public const string PeoplePlanCode = "people";
    public const int PeoplePlanIncludedEmployees = 25;

    /// <summary>The free HR plan: one login (the owner) and a small team. Moving to <see cref="PeoplePlanCode"/> lifts the limit.</summary>
    public const string HrFreePlanCode = "hrfree";
    public const int HrFreeIncludedEmployees = 10;
    public const int HrFreeIncludedUsers = 1;

    /// <summary>The free accounting-only plan. It never expires and never produces an invoice; moving up to a paid plan
    /// (essential and above) switches the company to the full product.</summary>
    public const string BooksPlanCode = "books";
    public const int BooksIncludedBranches = 1;
    public const int BooksIncludedUsers = 2;
    /// <summary>Sales plus purchase invoices a free company may create in a calendar month. 0 = unlimited: an invoice costs
    /// us a few kilobytes in that company's own database, so the cost of the free plan is the number of companies, not
    /// invoices. The check stays in place so a cap can be switched on later by changing this one number.</summary>
    public const int BooksMonthlyInvoiceLimit = 0;

    /// <summary>Roma POS (point of sale, restaurant, inventory and costing, purchasing). Its price is not set yet, so it is
    /// seeded as a negotiated plan — billing skips it until a real price list is added.</summary>
    public const string PosPlanCode = "pos";
    public const int PosPlanIncludedBranches = 1;
    /// <summary>The owner plus one cashier.</summary>
    public const int PosPlanIncludedUsers = 2;

    /// <summary>Paid POS plan (restaurant, cashier, inventory and costing, no accounting or HR): one branch, four users, no extras. Priced in Egypt (EGP), the Gulf (SAR) and the UK (GBP).
    /// Its company stays on the POS product, and AI is by prepaid credit only.</summary>
    public const string PosPlusPlanCode = "posplus";
    public const int PosPlusIncludedBranches = 1;
    public const int PosPlusIncludedUsers = 4;

    /// <summary>Egypt-only entry plan: one branch, five users, no extras (more means moving up to Essential).</summary>
    public const string MiniPlanCode = "mini";
    public const int MiniPlanIncludedBranches = 1;
    public const int MiniPlanIncludedUsers = 5;

    /// <summary>Egypt: how many paid extras a plan allows on top of what it includes. Mini allows none; every other
    /// plan allows 40% of its included branches/users (the same rule the public price calculator uses), e.g. Essential
    /// allows +1 branch and +4 users. Null = no cap (not Egypt, or an uncapped plan such as Enterprise or Roma HR).</summary>
    public static (int Branches, int Users)? EgyptExtrasCap(string planCode, int includedBranches, int includedUsers)
    {
        if (string.Equals(planCode, MiniPlanCode, StringComparison.OrdinalIgnoreCase) || string.Equals(planCode, PosPlusPlanCode, StringComparison.OrdinalIgnoreCase)) return (0, 0);
        if (includedBranches == int.MaxValue || includedUsers == int.MaxValue) return null;
        if (planCode.ToLowerInvariant() is not ("essential" or "business" or "professional")) return null;
        return ((int)Math.Round(includedBranches * 0.4, MidpointRounding.AwayFromZero), (int)Math.Round(includedUsers * 0.4, MidpointRounding.AwayFromZero));
    }

    /// <summary>Most active employees the full ERP plans allow (HR is part of them). Enterprise and any other plan are not capped.
    /// This is a safety ceiling for the shared servers, not a price lever.</summary>
    public static int? ErpEmployeeCap(string planCode) => planCode.ToLowerInvariant() switch
    {
        MiniPlanCode => 25,
        "essential" => 100,
        "business" => 250,
        "professional" => 500,
        _ => null,
    };

    /// <summary>Paying a year up front is charged as 10 of the 12 months — "two months free".</summary>
    public const int AnnualMonthsCharged = 10;
    public const int AnnualMonthsCovered = 12;

    /// <summary>Enterprise has no published price and no automatic discounts (annual "pay 10 get 12", Egypt founding price):
    /// it is quoted and invoiced by agreement when a real customer of that size appears.</summary>
    private static readonly HashSet<string> NoAutomaticDiscountPlans = new(StringComparer.OrdinalIgnoreCase) { "enterprise" };

    public static bool SupportsAnnual(string planCode) => !NoAutomaticDiscountPlans.Contains(planCode);

    public const string Sar = "SAR";
    public const string Egp = "EGP";
    public const string Gbp = "GBP";

    /// <summary>The other Gulf currencies are pegged to the USD, so (exactly as on the public page) each is the SAR
    /// list at a fixed rate, rounded to that currency's displayed decimals: units of currency per 1 SAR.</summary>
    private static readonly (string Currency, decimal Rate, int Decimals)[] GulfCurrencies =
    {
        ("AED", 0.98m, 0), ("QAR", 0.97m, 0), ("KWD", 0.082m, 1), ("BHD", 0.1m, 1), ("OMR", 0.1025m, 1),
    };

    private static readonly Dictionary<(string Plan, string Currency), PlanPriceSet> Prices = new()
    {
        // Gulf launch offer (SAR and the pegged Gulf currencies, which are this list at a fixed rate): the first FoundingCustomerLimit
        // customers pay the second number for their first FoundingInvoiceCount monthly invoices, with a smaller AI allowance meanwhile.
        [("essential", Sar)] = new(Sar, 149, 99, 15, 20),
        [("business", Sar)] = new(Sar, 249, 199, 15, 20),
        [("professional", Sar)] = new(Sar, 499, 399, 15, 20),
        // Enterprise: no published price (0) — quoted per customer, see NoAutomaticDiscountPlans.
        [("enterprise", Sar)] = new(Sar, 0, 0, 0, 0),

        // Egypt: its own price list (not a conversion). No launch discount on the ERP plans — the Mini plan is the entry price.
        [(MiniPlanCode, Egp)] = new(Egp, 499, 0, 0, 0),
        [(PosPlusPlanCode, Egp)] = new(Egp, 249, 0, 0, 0),
        [("essential", Egp)] = new(Egp, 999, 0, 200, 100),
        [("business", Egp)] = new(Egp, 2499, 0, 200, 100),
        [("professional", Egp)] = new(Egp, 4499, 0, 200, 100),
        [("enterprise", Egp)] = new(Egp, 0, 0, 0, 0),

        [("essential", Gbp)] = new(Gbp, 49, 0, 5, 3),
        [("business", Gbp)] = new(Gbp, 99, 0, 5, 3),
        [("professional", Gbp)] = new(Gbp, 179, 0, 5, 3),
        [("enterprise", Gbp)] = new(Gbp, 0, 0, 0, 0),

        // ROMA People (HR only): up to 25 employees, branches unlimited (so no per-branch overage) and a small
        // per-employee overage. Launch offer: the first FoundingCustomerLimit customers pay FoundingBase for their
        // first FoundingInvoiceCount invoices (any country). EGP and GBP are independent prices, like the ERP ones.
        // Roma POS: no price yet.
        [(PosPlanCode, Sar)] = new(Sar, 0, 0, 0, 0),
        [(PosPlanCode, Egp)] = new(Egp, 0, 0, 0, 0),
        [(PosPlanCode, Gbp)] = new(Gbp, 0, 0, 0, 0),

        [(HrFreePlanCode, Sar)] = new(Sar, 0, 0, 0, 0),
        [(HrFreePlanCode, Egp)] = new(Egp, 0, 0, 0, 0),
        [(HrFreePlanCode, Gbp)] = new(Gbp, 0, 0, 0, 0),

        // Roma Accounting is free everywhere.
        [(BooksPlanCode, Sar)] = new(Sar, 0, 0, 0, 0),
        [(BooksPlanCode, Egp)] = new(Egp, 0, 0, 0, 0),
        [(BooksPlanCode, Gbp)] = new(Gbp, 0, 0, 0, 0),

        // Roma HR and the paid Roma POS plan cost 49 SAR (and the same figure in the pegged Gulf currencies, at the fixed rates). No separate launch price.
        [(PeoplePlanCode, Sar)] = new(Sar, 49, 0, 0, 5),
        [(PosPlusPlanCode, Sar)] = new(Sar, 49, 0, 0, 0),
        // Egypt: 399 EGP up to 25 employees (below the Egyptian HR tools we compared), 20 EGP per extra employee, no separate launch price.
        [(PeoplePlanCode, Egp)] = new(Egp, 399, 0, 0, 20),
        // UK and Guernsey: £29 for Roma HR and for the paid Roma POS plan (the full ERP stays at £49 and up), no separate launch price.
        [(PeoplePlanCode, Gbp)] = new(Gbp, 29, 0, 0, 1),
        [(PosPlusPlanCode, Gbp)] = new(Gbp, 29, 0, 0, 0),
    };

    static SubscriptionPriceList()
    {
        foreach (var (currency, rate, decimals) in GulfCurrencies)
        {
            foreach (var plan in new[] { "essential", "business", "professional", "enterprise", PeoplePlanCode, HrFreePlanCode, BooksPlanCode, PosPlanCode, PosPlusPlanCode })
            {
                var sar = Prices[(plan, Sar)];
                Prices[(plan, currency)] = new PlanPriceSet(currency,
                    Math.Round(sar.Base * rate, decimals, MidpointRounding.AwayFromZero),
                    Math.Round(sar.FoundingBase * rate, decimals, MidpointRounding.AwayFromZero),
                    sar.ExtraBranch * rate, sar.ExtraUser * rate);
            }
        }
    }

    /// <summary>Every country is billed in its own currency (Guernsey and the UK both in sterling).</summary>
    public static string CurrencyFor(Country country) => country switch
    {
        Country.Egypt => Egp,
        Country.SaudiArabia => Sar,
        Country.UAE => "AED",
        Country.Bahrain => "BHD",
        Country.Oman => "OMR",
        Country.Qatar => "QAR",
        Country.Kuwait => "KWD",
        Country.UnitedKingdom or Country.Guernsey => Gbp,
        _ => Sar,
    };

    /// <summary>How many decimals an invoice amount in this currency is rounded to (matches the public page).</summary>
    public static int DecimalsFor(string currency)
        => currency.ToUpperInvariant() is Sar or Gbp ? 2 : GulfCurrencies.FirstOrDefault(c => c.Currency == currency.ToUpperInvariant()) is { Currency: not null } g ? g.Decimals : 0;

    public static PlanPriceSet? Find(string planCode, string currency)
        => Prices.GetValueOrDefault((planCode.ToLowerInvariant(), currency.ToUpperInvariant()));
}
