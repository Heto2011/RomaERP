using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Tenancy;
using RomaERP.Domain.Accounting;
using RomaERP.Domain.HR;
using RomaERP.Domain.Inventory;
using RomaERP.Domain.Tenancy;

namespace RomaERP.Infrastructure.Persistence.Seed;

/// <summary>Baseline data every tenant database needs — chart of accounts, fiscal year, cost center,
/// a default department/position, inventory basics, and company settings. Used by both the dev-seed
/// path (DbInitializer, for the demo tenant) and TenantProvisioningService (for real client tenants).</summary>
public static class TenantBaselineSeeder
{
    public static async Task SeedChartOfAccountsAsync(ApplicationDbContext context)
    {
        if (await context.Accounts.AnyAsync())
            return;

        var accounts = ChartOfAccountsFactory.BuildAccounts();
        await context.Accounts.AddRangeAsync(accounts);
        await context.SaveChangesAsync();
    }

    /// <summary>Backfills the two FX Gain/Loss accounts (added after go-live, alongside multi-currency) into
    /// tenant databases whose chart of accounts was already seeded before these existed. Safe to run on
    /// every startup — SeedChartOfAccountsAsync above is a no-op once any account exists, so this is the
    /// only path that reaches already-provisioned tenants.</summary>
    public static async Task EnsureFxAccountsAsync(ApplicationDbContext context)
    {
        var toAdd = new List<Account>();

        if (!await context.Accounts.AnyAsync(a => a.Code == "4210"))
        {
            var revenue = await context.Accounts.FirstOrDefaultAsync(a => a.Code == "4000");
            toAdd.Add(new Account
            {
                Code = "4210",
                NameAr = "أرباح فروق العملة",
                NameEn = "Foreign Exchange Gain",
                AccountType = AccountType.Revenue,
                Nature = AccountNature.Credit,
                ParentAccountId = revenue?.Id,
                IsControlAccount = false,
                Level = 2,
                IsActive = true
            });
        }

        if (!await context.Accounts.AnyAsync(a => a.Code == "5450"))
        {
            var expenses = await context.Accounts.FirstOrDefaultAsync(a => a.Code == "5000");
            toAdd.Add(new Account
            {
                Code = "5450",
                NameAr = "خسائر فروق العملة",
                NameEn = "Foreign Exchange Loss",
                AccountType = AccountType.Expense,
                Nature = AccountNature.Debit,
                ParentAccountId = expenses?.Id,
                IsControlAccount = false,
                Level = 2,
                IsActive = true
            });
        }

        if (toAdd.Count == 0)
            return;

        await context.Accounts.AddRangeAsync(toAdd);
        await context.SaveChangesAsync();
    }

    /// <summary>Adds the account that carries production conversion costs into inventory (IAS 2) to a company created before it existed.</summary>
    public static async Task EnsureManufacturingAccountsAsync(ApplicationDbContext context)
    {
        if (await context.Accounts.AnyAsync(a => a.Code == "5510")) return;
        var parent = await context.Accounts.FirstOrDefaultAsync(a => a.Code == "5000");
        context.Accounts.Add(new Account { Code = "5510", NameAr = "تكاليف تصنيع محمّلة على المخزون", NameEn = "Production Costs Capitalised to Inventory", AccountType = AccountType.Expense, Nature = AccountNature.Credit, ParentAccountId = parent?.Id, IsControlAccount = false, Level = 2, IsActive = true });
        await context.SaveChangesAsync();
    }

    /// <summary>Adds the UK payroll accounts (tax/NI and pension payables, employer NI and pension expenses) to a company
    /// created before they existed. Safe to run on every startup.</summary>
    public static async Task EnsureUkPayrollAccountsAsync(ApplicationDbContext context)
    {
        var wanted = new (string Code, string Ar, string En, AccountType Type, AccountNature Nature, string ParentCode, int Level)[]
        {
            ("2180", "ضرائب وتأمين وطني مستحقة (بريطانيا)", "Tax and National Insurance Payable (UK)", AccountType.Liability, AccountNature.Credit, "2100", 3),
            ("2185", "تأمينات اجتماعية مستحقة", "Social Insurance Payable", AccountType.Liability, AccountNature.Credit, "2100", 3),
            ("5165", "مصروف التأمينات الاجتماعية (حصة الشركة)", "Employer Social Insurance Expense", AccountType.Expense, AccountNature.Debit, "5000", 2),
            ("2190", "اشتراكات المعاش المستحقة (بريطانيا)", "Pension Contributions Payable (UK)", AccountType.Liability, AccountNature.Credit, "2100", 3),
            ("5160", "مصروف التأمين الوطني (حصة الشركة - بريطانيا)", "Employer National Insurance Expense (UK)", AccountType.Expense, AccountNature.Debit, "5000", 2),
            ("5170", "مصروف المعاش (حصة الشركة - بريطانيا)", "Employer Pension Expense (UK)", AccountType.Expense, AccountNature.Debit, "5000", 2),
        };

        var toAdd = new List<Account>();
        foreach (var (code, ar, en, type, nature, parentCode, level) in wanted)
        {
            if (await context.Accounts.AnyAsync(a => a.Code == code)) continue;
            var parent = await context.Accounts.FirstOrDefaultAsync(a => a.Code == parentCode);
            toAdd.Add(new Account { Code = code, NameAr = ar, NameEn = en, AccountType = type, Nature = nature, ParentAccountId = parent?.Id, IsControlAccount = false, Level = level, IsActive = true });
        }
        // Companies provisioned before Guernsey shared them carry the Egypt-only names; make them generic.
        foreach (var account in await context.Accounts.Where(a => (a.Code == "2185" || a.Code == "5165") && a.NameEn.Contains("(Egypt)")).ToListAsync())
        {
            account.NameEn = account.NameEn.Replace(" (Egypt)", "");
            account.NameAr = account.NameAr.Replace(" (مصر)", "").Replace(" - مصر", "");
        }

        if (toAdd.Count > 0) await context.Accounts.AddRangeAsync(toAdd);
        await context.SaveChangesAsync();
    }

    /// <summary>Makes sure a calendar fiscal year exists for <paramref name="year"/>, with its twelve open periods. Skips it when the company already has a
    /// year covering the start or end of that calendar year (including a company that keeps its own, non-calendar years). Without this a company that was set up
    /// in 2026 could not post a single invoice or payment dated 1 January 2027 onwards ("no open fiscal period").</summary>
    public static async Task<bool> EnsureFiscalYearAsync(ApplicationDbContext context, int year)
    {
        var first = new DateTime(year, 1, 1);
        var last = new DateTime(year, 12, 31);
        if (await context.FiscalYears.AnyAsync(y => (y.StartDate <= first && y.EndDate >= first) || (y.StartDate <= last && y.EndDate >= last)))
            return false;

        var fiscalYear = new FiscalYear { Name = $"السنة المالية {year}", StartDate = first, EndDate = last, IsClosed = false };
        fiscalYear.Periods = Enumerable.Range(1, 12).Select(month =>
        {
            var start = new DateTime(year, month, 1);
            return new FiscalPeriod
            {
                FiscalYearId = fiscalYear.Id, Name = start.ToString("MMMM yyyy"), PeriodNumber = month,
                StartDate = start, EndDate = start.AddMonths(1).AddDays(-1), IsClosed = false
            };
        }).ToList();
        context.FiscalYears.Add(fiscalYear);
        await context.SaveChangesAsync();
        return true;
    }

    public static async Task SeedFiscalYearAsync(ApplicationDbContext context)
    {
        if (await context.FiscalYears.AnyAsync())
            return;

        var year = DateTime.UtcNow.Year;
        var fiscalYear = new FiscalYear
        {
            Name = $"السنة المالية {year}",
            StartDate = new DateTime(year, 1, 1),
            EndDate = new DateTime(year, 12, 31),
            IsClosed = false
        };

        var periods = new List<FiscalPeriod>();
        for (var month = 1; month <= 12; month++)
        {
            var start = new DateTime(year, month, 1);
            periods.Add(new FiscalPeriod
            {
                FiscalYearId = fiscalYear.Id,
                Name = start.ToString("MMMM yyyy"),
                PeriodNumber = month,
                StartDate = start,
                EndDate = start.AddMonths(1).AddDays(-1),
                IsClosed = false
            });
        }

        fiscalYear.Periods = periods;
        context.FiscalYears.Add(fiscalYear);
        await context.SaveChangesAsync();

        // The next year too, so a company opened in December can post on 1 January.
        await EnsureFiscalYearAsync(context, year + 1);
    }

    public static async Task SeedCostCenterAsync(ApplicationDbContext context)
    {
        if (await context.CostCenters.AnyAsync())
            return;

        context.CostCenters.Add(new CostCenter
        {
            Code = "CC-000",
            NameAr = "مركز التكلفة العام",
            NameEn = "General Cost Center",
            IsActive = true
        });

        await context.SaveChangesAsync();
    }

    public static async Task SeedDepartmentAsync(ApplicationDbContext context)
    {
        if (await context.Departments.AnyAsync())
            return;

        var management = new Department
        {
            Code = "DEP-000",
            NameAr = "الإدارة العامة",
            NameEn = "General Management",
            IsActive = true
        };

        context.Departments.Add(management);
        await context.SaveChangesAsync();

        context.Positions.Add(new Position
        {
            Code = "POS-000",
            TitleAr = "مدير عام",
            TitleEn = "General Manager",
            DepartmentId = management.Id,
            IsActive = true
        });

        await context.SaveChangesAsync();
    }

    public static async Task SeedInventoryAsync(ApplicationDbContext context)
    {
        if (await context.Warehouses.AnyAsync())
            return;

        context.Warehouses.Add(new Warehouse
        {
            Code = "WH-000",
            NameAr = "المخزن الرئيسي",
            NameEn = "Main Warehouse",
            IsActive = true
        });

        context.ItemCategories.Add(new ItemCategory
        {
            Code = "CAT-000",
            NameAr = "تصنيف عام",
            NameEn = "General",
            IsActive = true
        });

        await context.SaveChangesAsync();
    }

    public static async Task SeedCompanySettingsAsync(ApplicationDbContext context, Country country, string companyNameAr, string companyNameEn, string? taxRegistrationNumber)
    {
        if (await context.CompanySettings.AnyAsync())
            return;

        var taxDefaults = CountryTaxDefaults.Get(country);
        context.CompanySettings.Add(new CompanySettings
        {
            CompanyNameAr = companyNameAr,
            CompanyNameEn = companyNameEn,
            Country = country,
            TaxRegistrationNumber = taxRegistrationNumber,
            VatRate = taxDefaults.VatRate,
            DefaultCurrency = taxDefaults.Currency,
            // A new Saudi company starts with GOSI payroll deductions on (at the standard rates, which the company
            // should confirm in Payroll Settings); every other country starts with it off.
            GosiEnabled = country == Country.SaudiArabia
        });

        await context.SaveChangesAsync();
    }
}
