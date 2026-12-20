using Microsoft.EntityFrameworkCore;
using RomaERP.Infrastructure.Persistence;
using RomaERP.Infrastructure.Persistence.Central;
using RomaERP.Infrastructure.Persistence.Seed;
using RomaERP.Infrastructure.Tenancy;

namespace RomaERP.API.BackgroundServices;

/// <summary>Keeps every company's fiscal years ahead of the calendar: the current year and the next one always exist, so on 1 January nobody
/// meets "no open fiscal period" when they raise an invoice or record a payment. Runs at startup, then every 12 hours. Only ever adds a missing
/// year; it never changes or closes an existing one.</summary>
public class FiscalYearBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(12);

    private readonly IServiceProvider _services;
    private readonly ILogger<FiscalYearBackgroundService> _logger;

    public FiscalYearBackgroundService(IServiceProvider services, ILogger<FiscalYearBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try { await EnsureForAllTenantsAsync(stoppingToken); }
            catch (Exception ex) { _logger.LogWarning(ex, "Fiscal year sweep failed; will retry next cycle."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task EnsureForAllTenantsAsync(CancellationToken ct)
    {
        using var centralScope = _services.CreateScope();
        var central = centralScope.ServiceProvider.GetRequiredService<CentralDbContext>();
        var tenants = await central.Tenants.AsNoTracking().Where(t => t.IsActive && t.DataDeletedAtUtc == null).ToListAsync(ct);
        var year = DateTime.UtcNow.Year;

        foreach (var tenant in tenants)
        {
            try
            {
                using var scope = _services.CreateScope();
                var registry = scope.ServiceProvider.GetRequiredService<ITenantRegistry>();
                var tenantContext = scope.ServiceProvider.GetRequiredService<TenantContext>();
                tenantContext.Resolve(tenant, registry.BuildConnectionString(tenant.DatabaseName));
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                foreach (var y in new[] { year, year + 1 })
                    if (await TenantBaselineSeeder.EnsureFiscalYearAsync(db, y))
                        _logger.LogInformation("Added fiscal year {Year} for company {CompanyCode}.", y, tenant.CompanyCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not check fiscal years for company {CompanyCode}.", tenant.CompanyCode);
            }
        }
    }
}
