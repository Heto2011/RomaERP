using RomaERP.Domain.Tenancy;

namespace RomaERP.Application.Common.Interfaces;

public record ProvisionTenantRequest(
    string CompanyCode,
    string CompanyNameAr,
    string CompanyNameEn,
    Country Country,
    string AdminEmail,
    string AdminPassword,
    string? TaxRegistrationNumber,
    bool IsDemo = false,
    int? DemoExpiryDays = null,
    bool SeedDemoData = false,
    ProductScope ProductScope = ProductScope.Full,
    BusinessType BusinessTypes = BusinessType.None,
    /// <summary>Free Roma HR / Roma POS companies: how many months they are free before they must subscribe. Null = no limit.</summary>
    int? FreeMonths = null);

public record TenantDto(
    Guid Id,
    string CompanyCode,
    string CompanyNameAr,
    string CompanyNameEn,
    Country Country,
    bool IsActive,
    bool IsDemo,
    DateTime? ExpiresAtUtc,
    DateTime CreatedAtUtc,
    ProductScope ProductScope,
    DateTime? DataDeletedAtUtc);

public record DataDeletionRequest(string RequestedByEmail, string? Reason, string ProcessedByEmail);

public record DataDeletionRecordDto(
    Guid Id,
    Guid TenantId,
    string CompanyCode,
    string CompanyNameAr,
    string CompanyNameEn,
    int ConfirmationNumber,
    string RequestedByEmail,
    string? Reason,
    DateTime RequestedAtUtc,
    string ProcessedByEmail,
    DateTime? CompletedAtUtc,
    string? FailureReason);

/// <summary>Creates a brand-new, fully isolated tenant: its own database, schema, chart of accounts, and Admin user.</summary>
public interface ITenantProvisioningService
{
    Task<TenantDto> ProvisionAsync(ProvisionTenantRequest request, CancellationToken ct = default);
    Task<List<TenantDto>> GetTenantsAsync(bool demoOnly, CancellationToken ct = default);

    /// <summary>Deactivates (never deletes) every demo tenant whose ExpiresAtUtc has passed — blocks login
    /// without touching any of the tenant's data, so it can always be reactivated by hand later.</summary>
    Task<int> DeactivateExpiredDemoTenantsAsync(CancellationToken ct = default);

    /// <summary>Honors a customer's official data-deletion request: physically drops the tenant's own SQL
    /// Server database, then permanently marks the tenant record as data-deleted. Always leaves behind a
    /// <see cref="DataDeletionRecordDto"/> proving the request was received and processed (or, if the drop
    /// itself fails, proving it was received and attempted) — that record is never deleted by anything in
    /// this app.</summary>
    Task<DataDeletionRecordDto> ProcessDataDeletionRequestAsync(Guid tenantId, DataDeletionRequest request, CancellationToken ct = default);

    /// <summary>Changes the company's login code (its database keeps its name). Signed-in users must log in
    /// again with the new code.</summary>
    Task<TenantDto> ChangeCompanyCodeAsync(Guid tenantId, string newCompanyCode, CancellationToken ct = default);

    /// <summary>Switches a company between Roma HR only and the full ERP + HR. Signed-in users pick it up on their next login.</summary>
    Task<TenantDto> ChangeProductScopeAsync(Guid tenantId, ProductScope scope, CancellationToken ct = default);

    /// <summary>System-console "delete forever": drops the company's database and removes the company, its
    /// subscription, invoices and activity trail from the central database so its code is free again. Refuses
    /// if the company has paid invoices (accounting records). Leaves one <see cref="DataDeletionRecordDto"/>
    /// behind as proof. Irreversible.</summary>
    Task<DataDeletionRecordDto> DeleteTenantPermanentlyAsync(Guid tenantId, string confirmCompanyCode, string processedBy, CancellationToken ct = default, bool allowDormantNewCompany = false);

    Task<List<DataDeletionRecordDto>> GetDataDeletionRecordsAsync(CancellationToken ct = default);
}
