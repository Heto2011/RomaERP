using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RomaERP.Application.Common;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Identity;
using RomaERP.Infrastructure.Persistence;
using RomaERP.Infrastructure.Persistence.Central;
using RomaERP.Infrastructure.Persistence.Seed;

namespace RomaERP.Infrastructure.Tenancy;

/// <summary>Creates a brand-new tenant end to end: registers it centrally, creates its own database,
/// applies the schema, and seeds the chart of accounts, roles, Admin user, and company/tax settings.
/// Borrows a fresh DI scope and force-resolves its ITenantContext to the new tenant before touching
/// ApplicationDbContext, so it reuses the exact same DbContext/Identity wiring every other request uses.</summary>
public class TenantProvisioningService : ITenantProvisioningService
{
    private static readonly Regex CompanyCodePattern = new("^[a-z0-9][a-z0-9-]{1,48}[a-z0-9]$", RegexOptions.Compiled);
    private static readonly Regex DatabaseNamePattern = new("^[A-Za-z0-9_]+$", RegexOptions.Compiled);

    private readonly CentralDbContext _central;
    private readonly ITenantRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;

    public TenantProvisioningService(CentralDbContext central, ITenantRegistry registry, IServiceScopeFactory scopeFactory)
    {
        _central = central;
        _registry = registry;
        _scopeFactory = scopeFactory;
    }

    public async Task<TenantDto> ProvisionAsync(ProvisionTenantRequest request, CancellationToken ct = default)
    {
        var companyCode = request.CompanyCode.Trim().ToLowerInvariant();
        if (!CompanyCodePattern.IsMatch(companyCode))
            throw new ValidationAppException("كود الشركة لازم يكون حروف إنجليزية صغيرة وأرقام وشرطات بس، من 3 لـ 50 حرف.");

        if (await _central.Tenants.AnyAsync(t => t.CompanyCode == companyCode, ct))
            throw new ValidationAppException("كود الشركة ده مستخدم قبل كده.");

        var databaseName = $"RomaERP_{companyCode.Replace('-', '_')}";
        var tenant = new Tenant
        {
            CompanyCode = companyCode,
            CompanyNameAr = request.CompanyNameAr,
            CompanyNameEn = request.CompanyNameEn,
            Country = request.Country,
            DatabaseName = databaseName,
            IsActive = true,
            IsDemo = request.IsDemo,
            ExpiresAtUtc = request.IsDemo && request.DemoExpiryDays is { } days ? DateTime.UtcNow.AddDays(days) : null,
            FreeUntilUtc = request.FreeMonths is { } freeMonths ? DateTime.UtcNow.AddMonths(freeMonths) : null,
            ProductScope = request.ProductScope,
            BusinessTypes = request.BusinessTypes
        };

        _central.Tenants.Add(tenant);
        _central.TenantActivities.Add(TenantActivityLog.Build(tenant.Id, tenant.CompanyCode, "Company", "Company created", tenant.IsDemo ? "trial" : "paid", "system"));
        await _central.SaveChangesAsync(ct);

        var connectionString = _registry.BuildConnectionString(databaseName);

        using var scope = _scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<TenantContext>();
        tenantContext.Resolve(tenant, connectionString);

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync(ct);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await DbInitializer.SeedRolesAsync(roleManager);
        await DbInitializer.SeedSingleAdminAsync(userManager, request.AdminEmail, request.AdminPassword);

        if (request.ProductScope == ProductScope.PeopleOnly)
        {
            var adminUser = await userManager.FindByEmailAsync(request.AdminEmail);
            if (adminUser is not null)
                await userManager.AddClaimAsync(adminUser, new Claim(ModulePermissions.ClaimType, ModulePermissions.HR));
        }

        await TenantBaselineSeeder.SeedChartOfAccountsAsync(db);
        await TenantBaselineSeeder.SeedFiscalYearAsync(db);
        await TenantBaselineSeeder.SeedCostCenterAsync(db);
        await TenantBaselineSeeder.SeedDepartmentAsync(db);
        await TenantBaselineSeeder.SeedInventoryAsync(db);
        await TenantBaselineSeeder.SeedCompanySettingsAsync(db, request.Country, request.CompanyNameAr, request.CompanyNameEn, request.TaxRegistrationNumber);

        if (request.SeedDemoData)
            await TenantDemoDataSeeder.SeedAsync(scope.ServiceProvider, db, ct);

        return MapTenant(tenant);
    }

    public async Task<List<TenantDto>> GetTenantsAsync(bool demoOnly, CancellationToken ct = default)
    {
        var query = _central.Tenants.AsNoTracking().AsQueryable();
        if (demoOnly)
            query = query.Where(t => t.IsDemo);

        var tenants = await query.OrderByDescending(t => t.CreatedAtUtc).ToListAsync(ct);
        return tenants.Select(MapTenant).ToList();
    }

    public async Task<int> DeactivateExpiredDemoTenantsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var expired = await _central.Tenants
            .Where(t => t.IsDemo && t.IsActive && t.ExpiresAtUtc != null && t.ExpiresAtUtc < now)
            .ToListAsync(ct);

        foreach (var tenant in expired)
        {
            tenant.IsActive = false;
            _central.TenantActivities.Add(TenantActivityLog.Build(tenant.Id, tenant.CompanyCode, "Status", "Trial expired — company locked", "data is kept", "automatic"));
        }

        await _central.SaveChangesAsync(ct);
        return expired.Count;
    }

    public async Task<DataDeletionRecordDto> ProcessDataDeletionRequestAsync(Guid tenantId, DataDeletionRequest request, CancellationToken ct = default)
    {
        var tenant = await _central.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

        if (tenant.DataDeletedAtUtc is not null)
            throw new ValidationAppException("بيانات الشركة دي اتمسحت رسميًا قبل كده — مينفعش تتكرر.");

        // A real customer's data is only erased on an official request, so the requester's e-mail must be an active
        // Admin of that very company (the customer's official e-mail), not just whatever was typed in the form.
        if (tenant.CreatedAtUtc >= LegacyTestCleanupCutoffUtc)
            await EnsureRequesterIsCompanyAdminAsync(tenant, request.RequestedByEmail, ct);

        var record = new DataDeletionRecord
        {
            TenantId = tenant.Id,
            CompanyCode = tenant.CompanyCode,
            CompanyNameAr = tenant.CompanyNameAr,
            CompanyNameEn = tenant.CompanyNameEn,
            RequestedByEmail = request.RequestedByEmail,
            Reason = request.Reason,
            RequestedAtUtc = DateTime.UtcNow,
            ProcessedByEmail = request.ProcessedByEmail,
        };
        _central.DataDeletionRecords.Add(record);
        _central.TenantActivities.Add(TenantActivityLog.Build(tenant.Id, tenant.CompanyCode, "Company", "Data deletion requested", $"ref #{record.ConfirmationNumber}", request.ProcessedByEmail ?? "system console"));
        // Saved before the drop below is even attempted — this proof of the request must exist even if
        // the drop itself fails partway, so support can always show it was received and acted on.
        await _central.SaveChangesAsync(ct);

        if (!DatabaseNamePattern.IsMatch(tenant.DatabaseName))
        {
            record.FailureReason = "اسم قاعدة البيانات غير متوقع — راجع الدعم الفني قبل المتابعة يدويًا.";
            await _central.SaveChangesAsync(ct);
            throw new ValidationAppException($"اتسجل طلب الحذف (مرجع #{record.ConfirmationNumber}) لكن الحذف الفعلي محتاج مراجعة يدوية.");
        }

        try
        {
            await DropTenantDatabaseAsync(tenant.DatabaseName, ct);
        }
        catch (Exception ex)
        {
            record.FailureReason = ex.Message;
            await _central.SaveChangesAsync(ct);
            throw new ValidationAppException($"اتسجل طلب الحذف (مرجع #{record.ConfirmationNumber}) لكن حذف قاعدة البيانات فشل: {ex.Message} — راجع السيرفر يدويًا.");
        }

        tenant.IsActive = false;
        tenant.DataDeletedAtUtc = DateTime.UtcNow;
        record.CompletedAtUtc = tenant.DataDeletedAtUtc;
        await _central.SaveChangesAsync(ct);

        return MapDeletionRecord(record);
    }

    public async Task<TenantDto> ChangeCompanyCodeAsync(Guid tenantId, string newCompanyCode, CancellationToken ct = default)
    {
        var tenant = await _central.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

        var newCode = (newCompanyCode ?? string.Empty).Trim().ToLowerInvariant();
        if (!CompanyCodePattern.IsMatch(newCode))
            throw new ValidationAppException("كود الشركة لازم يكون حروف إنجليزية صغيرة وأرقام وشرطات بس، من 3 لـ 50 حرف.");
        if (newCode == tenant.CompanyCode)
            throw new ValidationAppException("ده نفس الكود الحالي.");
        if (await _central.Tenants.AnyAsync(t => t.CompanyCode == newCode, ct))
            throw new ValidationAppException("كود الشركة ده مستخدم قبل كده.");

        var oldCode = tenant.CompanyCode;
        // The database keeps its own name (stored on the tenant) — only the login code changes.
        tenant.CompanyCode = newCode;
        foreach (var a in _central.TenantActivities.Where(a => a.TenantId == tenantId))
            a.CompanyCode = newCode;
        foreach (var t in _central.SupportTickets.Where(t => t.CompanyCode == oldCode))
            t.CompanyCode = newCode;
        _central.TenantActivities.Add(TenantActivityLog.Build(tenant.Id, newCode, "Company", "Company code changed", $"{oldCode} → {newCode}", "system console"));
        await _central.SaveChangesAsync(ct);
        return MapTenant(tenant);
    }

    public async Task<TenantDto> ChangeProductScopeAsync(Guid tenantId, ProductScope scope, CancellationToken ct = default)
    {
        var tenant = await _central.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);
        if (tenant.ProductScope == scope)
            return MapTenant(tenant);

        var before = tenant.ProductScope;
        tenant.ProductScope = scope;
        _central.TenantActivities.Add(TenantActivityLog.Build(tenant.Id, tenant.CompanyCode, "Company", "Product access changed",
            $"{ScopeLabel(before)} → {ScopeLabel(scope)}", "system console"));
        await _central.SaveChangesAsync(ct);
        return MapTenant(tenant);
    }

    private static string ScopeLabel(ProductScope scope) => scope switch
    {
        ProductScope.PeopleOnly => "Roma HR only",
        ProductScope.BooksOnly => "Roma Accounting (free)",
        ProductScope.PosOnly => "Roma POS",
        _ => "Full ERP + HR"
    };

    /// <summary>Every company created before this moment was a test or demo company, so the system console may erase
    /// it completely (even if its test invoices were marked paid). Every company created at or after it is a real
    /// customer: it can only go through the official data-deletion request (an admin's e-mail to support, recorded
    /// with the requester's address and a confirmation number), never through "delete forever".</summary>
    public static readonly DateTime LegacyTestCleanupCutoffUtc = new(2026, 11, 4, 3, 0, 0, DateTimeKind.Utc);

    /// <summary>The decision itself, kept separate so it can be tested without a database.</summary>
    public static void EnsureOfficialRequester(ApplicationUser? user, bool isAdmin)
    {
        if (user is null || !user.IsActive || !isAdmin)
            throw new ValidationAppException("إيميل صاحب الطلب لازم يكون الإيميل الرسمي لأدمن الشركة نفسها (مستخدم Admin نشط جواها) — الطلب اترفض ومحدش اتمسح.");
    }

    private async Task EnsureRequesterIsCompanyAdminAsync(Tenant tenant, string? requestedByEmail, CancellationToken ct)
    {
        var email = requestedByEmail?.Trim();
        if (string.IsNullOrEmpty(email))
            throw new ValidationAppException("لازم تكتب إيميل صاحب الطلب (أدمن الشركة).");

        using var scope = _scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<TenantContext>();
        tenantContext.Resolve(tenant, _registry.BuildConnectionString(tenant.DatabaseName));
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(email);
        EnsureOfficialRequester(user, user is not null && await userManager.IsInRoleAsync(user, "Admin"));
    }

    public static void EnsureLegacyTestCompany(Tenant tenant)
    {
        if (tenant.CreatedAtUtc >= LegacyTestCleanupCutoffUtc)
            throw new ValidationAppException("دي شركة عميل فعلية — مينفعش تتمسح من هنا (الشركة اللي ما حدش دخل عليها من 15 يوم أو أكتر وملهاش فواتير اشتراك بس هي اللي بتتمسح من هنا). المسح بيتم بس بعد طلب رسمي من أدمن الشركة على support@romagroup.app، ومن صفحة Data deletion (بيتسجّل فيها إيميل صاحب الطلب ورقم تأكيد).");
    }

    public async Task<DataDeletionRecordDto> DeleteTenantPermanentlyAsync(Guid tenantId, string confirmCompanyCode, string processedBy, CancellationToken ct = default, bool allowDormantNewCompany = false)
    {
        var tenant = await _central.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), tenantId);

        if (!string.Equals(confirmCompanyCode?.Trim(), tenant.CompanyCode, StringComparison.OrdinalIgnoreCase))
            throw new ValidationAppException("كود الشركة المكتوب مش مطابق — اتلغى الحذف.");

        // A newer company is protected, except one the caller has already verified never started (see IsDormantAndDeletableAsync).
        if (!allowDormantNewCompany) EnsureLegacyTestCompany(tenant);

        if (!DatabaseNamePattern.IsMatch(tenant.DatabaseName))
            throw new ValidationAppException("اسم قاعدة البيانات غير متوقع — راجع الدعم الفني قبل الحذف.");

        var record = new DataDeletionRecord
        {
            TenantId = tenant.Id,
            CompanyCode = tenant.CompanyCode,
            CompanyNameAr = tenant.CompanyNameAr,
            CompanyNameEn = tenant.CompanyNameEn,
            RequestedByEmail = processedBy,
            Reason = "Company removed permanently from the system console",
            RequestedAtUtc = DateTime.UtcNow,
            ProcessedByEmail = processedBy,
        };
        _central.DataDeletionRecords.Add(record);
        // Saved first, so a durable trace exists even if the drop below fails.
        await _central.SaveChangesAsync(ct);

        try
        {
            await DropTenantDatabaseAsync(tenant.DatabaseName, ct);
        }
        catch (Exception ex)
        {
            record.FailureReason = ex.Message;
            await _central.SaveChangesAsync(ct);
            throw new ValidationAppException($"حذف قاعدة بيانات الشركة فشل: {ex.Message} — محدش اتمسح من السجلات.");
        }

        _central.SubscriptionInvoices.RemoveRange(_central.SubscriptionInvoices.Where(i => i.TenantId == tenantId));
        _central.Subscriptions.RemoveRange(_central.Subscriptions.Where(s => s.TenantId == tenantId));
        _central.TenantActivities.RemoveRange(_central.TenantActivities.Where(a => a.TenantId == tenantId));
        _central.Tenants.Remove(tenant);
        record.CompletedAtUtc = DateTime.UtcNow;
        await _central.SaveChangesAsync(ct);

        return MapDeletionRecord(record);
    }

    public async Task<List<DataDeletionRecordDto>> GetDataDeletionRecordsAsync(CancellationToken ct = default)
    {
        var records = await _central.DataDeletionRecords.AsNoTracking().OrderByDescending(r => r.RequestedAtUtc).ToListAsync(ct);
        return records.Select(MapDeletionRecord).ToList();
    }

    /// <summary>Connects to the tenant's SQL Server as "master" (a tenant database can't drop itself)
    /// and drops it, kicking out any lingering connections first.</summary>
    private async Task DropTenantDatabaseAsync(string databaseName, CancellationToken ct)
    {
        var masterConnectionString = _registry.BuildConnectionString("master");
        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync(ct);

        await using var command = connection.CreateCommand();
        command.CommandTimeout = 120;
        command.CommandText = $@"
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{databaseName}];
            END";
        await command.ExecuteNonQueryAsync(ct);
    }

    private static TenantDto MapTenant(Tenant t) => new(
        t.Id, t.CompanyCode, t.CompanyNameAr, t.CompanyNameEn, t.Country, t.IsActive, t.IsDemo,
        t.ExpiresAtUtc, t.CreatedAtUtc, t.ProductScope, t.DataDeletedAtUtc);

    private static DataDeletionRecordDto MapDeletionRecord(DataDeletionRecord r) => new(
        r.Id, r.TenantId, r.CompanyCode, r.CompanyNameAr, r.CompanyNameEn, r.ConfirmationNumber,
        r.RequestedByEmail, r.Reason, r.RequestedAtUtc, r.ProcessedByEmail, r.CompletedAtUtc, r.FailureReason);
}
