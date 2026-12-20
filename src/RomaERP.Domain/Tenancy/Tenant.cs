using RomaERP.Domain.Common;

namespace RomaERP.Domain.Tenancy;

/// <summary>Which product a tenant signed up for — controls what the frontend shows them after login, not
/// a hard data boundary (a PeopleOnly tenant's data is exactly as isolated as any other tenant's, since
/// isolation comes from the database-per-tenant design, not from this flag).</summary>
public enum ProductScope
{
    /// <summary>The full RomaERP suite — accounting, inventory, sales, HR, POS, everything.</summary>
    Full = 1,

    /// <summary>Signed up for ROMA People only — lands straight in the HR portal after login and the main
    /// app's sidebar only shows the sections an HR-only customer needs (general, HR, user administration).</summary>
    PeopleOnly = 2,

    /// <summary>The free Roma Accounting plan: accounting, sales and purchasing only, with small limits (see
    /// <see cref="SubscriptionPriceList.BooksIncludedUsers"/> and friends). No POS, inventory, HR, AI or e-invoicing.</summary>
    BooksOnly = 3,

    /// <summary>Roma POS: point of sale, restaurant, inventory and costing, purchasing and the reports, with the accounting
    /// running quietly behind it (sales and purchases post their own entries). No journal screens, no HR.</summary>
    PosOnly = 4
}

/// <summary>Registry row in the central database — points a company code at its own isolated database.</summary>
/// <summary>What the company does, chosen at signup (one or several). It only decides which sections the app shows
/// first (the rest stay one click away under "show all sections"); data and permissions are identical for every type.</summary>
[Flags]
public enum BusinessType
{
    /// <summary>Not chosen (every company created before this existed) — the whole app is shown.</summary>
    None = 0,
    Restaurant = 1,
    Retail = 2,
    Services = 4,
    Wholesale = 8,
    Manufacturing = 16,
    /// <summary>Contracting has no project module yet; the choice is kept so we know who is waiting for it.</summary>
    Contracting = 32
}

public class Tenant : AuditableEntity
{
    public string CompanyCode { get; set; } = string.Empty;
    public string CompanyNameAr { get; set; } = string.Empty;
    public string CompanyNameEn { get; set; } = string.Empty;
    public Country Country { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    /// <summary>Who to contact about this company, from its signup: the owner's name, e-mail and (optional) mobile/WhatsApp. Shown to the platform
    /// owner in the system console. Older companies have none and fall back to their Admin user.</summary>
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public ProductScope ProductScope { get; set; } = ProductScope.Full;
    public BusinessType BusinessTypes { get; set; } = BusinessType.None;

    /// <summary>Marks a tenant created for a sales demo rather than a real customer, so it can be tracked
    /// and later deactivated separately from paying tenants.</summary>
    public bool IsDemo { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }

    /// <summary>When a free Roma HR or Roma POS company's free period ends (see <see cref="FreeTrialWindow"/>). Null for every other
    /// company, and cleared the moment the company moves to a paid plan. Roma Accounting is free for good, so it never has one.</summary>
    public DateTime? FreeUntilUtc { get; set; }

    /// <summary>Set once this tenant's own database has actually been dropped in response to a data
    /// deletion request (see <see cref="DataDeletionRecord"/>) — distinct from IsActive, which just means
    /// "suspended" (data still exists, can be reactivated). A tenant with this set can never be
    /// reactivated; the company code stays reserved so it's never handed to someone else.</summary>
    public DateTime? DataDeletedAtUtc { get; set; }
}
