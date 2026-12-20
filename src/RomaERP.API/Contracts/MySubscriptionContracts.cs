namespace RomaERP.API.Contracts;

/// <summary>Where a customer sends a subscription payment. Filled from configuration
/// (BankTransfer:*/InstaPay:*), never hardcoded — see appsettings.json / deploy secrets.</summary>
public record BankTransferInfoDto(
    bool Configured, string? AccountName, string? Iban, string? Swift, string? BankName, string? InstaPayMobile);

public record ReportInvoicePaymentRequest(string? PaymentReference, string? Note);

/// <summary>What a company on a free single product can step up to: the full suite in one place (all products connected), with its size and price.</summary>
public record UpgradeOfferPlanDto(string PlanCode, int IncludedBranches, int IncludedUsers, decimal Price, decimal? ListPrice, bool LaunchOffer);
/// <summary>A limit of the free plan the company has reached: Kind is "employees", "users" or "branches".</summary>
public record UpgradeLimitDto(string Kind, int Used, int Limit);
/// <summary>The paid version of the free product a company is on (Roma HR or Roma POS): its monthly price in the company's currency and what it includes.</summary>
public record StandalonePlanDto(string PlanCode, decimal Price, string Currency, int? IncludedEmployees, int IncludedUsers, int? IncludedBranches);

public record UpgradeOfferDto(bool Show, string Currency, List<UpgradeOfferPlanDto> Plans, List<UpgradeLimitDto>? ReachedLimits = null, StandalonePlanDto? Standalone = null);
