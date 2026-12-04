using RomaERP.Domain.Tenancy;

namespace RomaERP.Application.Common.Interfaces;

public record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string NameAr,
    string NameEn,
    decimal MonthlyBasePrice,
    int IncludedBranches,
    int IncludedUsers,
    bool IsCustomPricing,
    bool IsActive);

public record TenantSubscriptionDto(
    Guid TenantId,
    string CompanyCode,
    string CompanyNameAr,
    string CompanyNameEn,
    bool TenantIsActive,
    Guid SubscriptionId,
    Guid PlanId,
    string PlanCode,
    string PlanNameAr,
    SubscriptionStatus Status,
    DateTime CurrentPeriodStart,
    DateTime CurrentPeriodEnd,
    Guid? BillingAccountId,
    string PaymentProvider,
    int CurrentBranches,
    int CurrentUsers,
    decimal OutstandingAmount,
    string Currency,
    int OverdueDays,
    BillingPeriod BillingPeriod,
    // What the plan includes (null = unlimited) and what each extra costs per month in the tenant's currency, so the
    // customer can see where they stand against their limit and what going over costs.
    int? IncludedBranches = null,
    int? IncludedUsers = null,
    decimal ExtraBranchPrice = 0,
    decimal ExtraUserPrice = 0,
    RomaERP.Domain.Tenancy.ProductScope ProductScope = RomaERP.Domain.Tenancy.ProductScope.Full,
    // How far the company got: its last login, how many real records it made, and one word for it. Only filled in the system console list.
    DateTime? LastLoginAtUtc = null,
    int SalesInvoiceCount = 0,
    int PurchaseInvoiceCount = 0,
    int RestaurantOrderCount = 0,
    int EmployeeCount = 0,
    string? ActivationStatus = null,
    // Who to contact: from the signup, or (older companies) the Admin user of its own database.
    string? ContactName = null,
    string? ContactEmail = null,
    string? ContactPhone = null,
    // A temporary plan discount: percent off while months are left.
    decimal DiscountPercent = 0,
    int DiscountMonthsLeft = 0,
    // When the company was opened (signed up). Shown in the console so the 15-day wait for never-started companies can be seen.
    DateTime? CreatedAtUtc = null);

public record SubscriptionInvoiceDto(
    Guid Id,
    Guid TenantId,
    string CompanyNameAr,
    string PlanCode,
    string PlanNameAr,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal BaseAmount,
    int ExtraBranches,
    decimal ExtraBranchesAmount,
    int ExtraUsers,
    decimal ExtraUsersAmount,
    decimal MultiCompanyDiscountAmount,
    decimal TotalAmount,
    string Currency,
    SubscriptionInvoiceStatus Status,
    DateTime DueDateUtc,
    DateTime? PaidAtUtc,
    string? PaymentReference,
    decimal PromoDiscountAmount = 0);

public record TenantActivityDto(Guid Id, DateTime OccurredAtUtc, string Category, string Action, string? Details, string? Actor);

public record BillingRunResultDto(int InvoicesGenerated, int AutoCharged, int Suspended, List<string> Notes);

/// <summary>Owns the recurring monthly billing lifecycle for every tenant: plans, subscriptions, generating
/// due invoices (with branch/user overage and multi-company discount, mirroring marketing/roma-erp.html),
/// attempting auto-charge where a real gateway is configured, and suspending tenants that stay unpaid past
/// the grace period. Not tenant-scoped — this is platform/central data.</summary>
public interface ISubscriptionBillingService
{
    Task<List<SubscriptionPlanDto>> GetPlansAsync(CancellationToken ct = default);
    Task<List<TenantSubscriptionDto>> GetTenantSubscriptionsAsync(CancellationToken ct = default);
    /// <summary>One page of companies (optionally filtered by code/name) — usage is only counted for the companies returned.</summary>
    Task<(List<TenantSubscriptionDto> Items, int Total)> GetTenantSubscriptionsPageAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    /// <summary>Makes sure the company has its subscription row (it is otherwise created the first time someone looks at billing), so plan limits and
    /// the upgrade note work from the very first login.</summary>
    Task EnsureSubscriptionAsync(Guid tenantId, CancellationToken ct = default);
    Task<List<TenantActivityDto>> GetTenantActivityAsync(Guid tenantId, int take, CancellationToken ct = default);
    Task<TenantSubscriptionDto> SetPlanAsync(Guid tenantId, Guid planId, CancellationToken ct = default);
    Task<TenantSubscriptionDto> SetBillingAccountAsync(Guid tenantId, Guid? billingAccountId, CancellationToken ct = default);
    /// <summary>The owner confirms a customer's first payment: turns a trial tenant into a permanent paying one
    /// (clears the trial expiry), sets the plan, opens a one-month period and records that month's invoice as paid.</summary>
    Task<TenantSubscriptionDto> ActivatePaidAsync(Guid tenantId, Guid planId, string? paymentReference, BillingPeriod billingPeriod = BillingPeriod.Monthly, CancellationToken ct = default);
    /// <summary>Switches how the NEXT renewal is billed (monthly or one annual invoice). The period already paid is untouched.</summary>
    /// <summary>Gives one company a temporary discount: percent off each monthly invoice for a number of months (0 clears it).</summary>
    /// <summary>Starts a customer on a plan with some months free: it is active at once, nothing is invoiced until those months end,
    /// and the normal billing run invoices it the moment they do.</summary>
    Task<TenantSubscriptionDto> StartWithFreeMonthsAsync(Guid tenantId, Guid planId, int months, CancellationToken ct = default);
    /// <summary>True only for a company that never logged in or made anything, is at least 15 days old and was never billed: the one kind of
    /// newer company the console may erase. A database that cannot be read counts as "not safe".</summary>
    Task<bool> IsDormantAndDeletableAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantSubscriptionDto> SetDiscountAsync(Guid tenantId, decimal percent, int months, CancellationToken ct = default);
    Task<TenantSubscriptionDto> SetBillingPeriodAsync(Guid tenantId, BillingPeriod billingPeriod, CancellationToken ct = default);
    Task<TenantSubscriptionDto> SuspendAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantSubscriptionDto> ReactivateAsync(Guid tenantId, CancellationToken ct = default);
    Task<List<SubscriptionInvoiceDto>> GetInvoicesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<SubscriptionInvoiceDto> MarkInvoicePaidAsync(Guid invoiceId, string? paymentReference, CancellationToken ct = default);
    Task<BillingRunResultDto> RunBillingCycleAsync(CancellationToken ct = default);
}
