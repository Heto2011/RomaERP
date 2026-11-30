using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Domain.Accounting;
using RomaERP.Domain.Assistant;
using RomaERP.Domain.Audit;
using RomaERP.Domain.Common;
using RomaERP.Domain.HR;
using RomaERP.Domain.Inventory;
using RomaERP.Domain.Purchasing;
using RomaERP.Domain.Restaurant;
using RomaERP.Domain.Sales;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Identity;

namespace RomaERP.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    private static readonly HashSet<string> AuditExcludedProperties = new()
    {
        "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "NormalizedEmail", "NormalizedUserName",
    };

    private readonly ICurrentUserService? _currentUser;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ICurrentUserService? currentUser = null) : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Account> Accounts => Set<Account>();

    public async Task<(HashSet<Guid> Ids, bool Complete)> GetAccountIdsInUseAsync(CancellationToken cancellationToken = default)
    {
        var used = new HashSet<Guid>(await JournalEntryLines.Select(l => l.AccountId).Distinct().ToListAsync(cancellationToken));
        if (!Database.IsRelational()) return (used, true);
        try
        {
            var accountType = Model.FindEntityType(typeof(Account))!;
            foreach (var entityType in Model.GetEntityTypes())
            {
                var table = entityType.GetTableName();
                if (table is null || entityType == accountType) continue;
                foreach (var fk in entityType.GetForeignKeys().Where(f => f.PrincipalEntityType == accountType))
                {
                    if (fk.Properties.Count != 1) return (used, false);
                    var column = fk.Properties[0].GetColumnName(Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table(table, entityType.GetSchema()));
                    if (column is null) return (used, false);
                    // Names come from the EF model, never from a user, so building the statement from them is safe.
                    var sql = $"SELECT DISTINCT [{column}] AS [Value] FROM [{entityType.GetSchema() ?? "dbo"}].[{table}] WHERE [{column}] IS NOT NULL";
                    used.UnionWith(await Database.SqlQueryRaw<Guid>(sql).ToListAsync(cancellationToken));
                }
            }
            return (used, true);
        }
        catch
        {
            return (used, false);
        }
    }
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BankFeedTransaction> BankFeedTransactions => Set<BankFeedTransaction>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<ManualProfitEntry> ManualProfitEntries => Set<ManualProfitEntry>();
    public DbSet<FiscalYear> FiscalYears => Set<FiscalYear>();
    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<DepreciationRun> DepreciationRuns => Set<DepreciationRun>();
    public DbSet<DepreciationRunLine> DepreciationRunLines => Set<DepreciationRunLine>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<SalaryComponent> SalaryComponents => Set<SalaryComponent>();
    public DbSet<EmployeeSalaryComponent> EmployeeSalaryComponents => Set<EmployeeSalaryComponent>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollRunLine> PayrollRunLines => Set<PayrollRunLine>();
    public DbSet<EmployeeDebt> EmployeeDebts => Set<EmployeeDebt>();
    public DbSet<EmployeeDebtDeduction> EmployeeDebtDeductions => Set<EmployeeDebtDeduction>();
    public DbSet<WorkLocation> WorkLocations => Set<WorkLocation>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<EmployeeRequest> EmployeeRequests => Set<EmployeeRequest>();
    public DbSet<EmployeeContract> EmployeeContracts => Set<EmployeeContract>();
    public DbSet<WorkShift> WorkShifts => Set<WorkShift>();
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<ExpensePolicy> ExpensePolicies => Set<ExpensePolicy>();
    public DbSet<RecurringExpense> RecurringExpenses => Set<RecurringExpense>();
    public DbSet<AssistantChatSession> AssistantChatSessions => Set<AssistantChatSession>();
    public DbSet<AssistantActionLog> AssistantActionLogs => Set<AssistantActionLog>();
    public DbSet<ReviewCycle> ReviewCycles => Set<ReviewCycle>();
    public DbSet<ReviewAssignment> ReviewAssignments => Set<ReviewAssignment>();
    public DbSet<Survey> Surveys => Set<Survey>();
    public DbSet<SurveyQuestion> SurveyQuestions => Set<SurveyQuestion>();
    public DbSet<SurveyResponse> SurveyResponses => Set<SurveyResponse>();
    public DbSet<SurveyAnswer> SurveyAnswers => Set<SurveyAnswer>();
    public DbSet<SurveyParticipation> SurveyParticipations => Set<SurveyParticipation>();
    public DbSet<ShiftAssignment> ShiftAssignments => Set<ShiftAssignment>();

    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<ManufacturingSite> ManufacturingSites => Set<ManufacturingSite>();
    public DbSet<BranchItemMinimum> BranchItemMinimums => Set<BranchItemMinimum>();
    public DbSet<StockTransferLine> StockTransferLines => Set<StockTransferLine>();
    public DbSet<PhysicalStockCount> PhysicalStockCounts => Set<PhysicalStockCount>();
    public DbSet<WasteEntry> WasteEntries => Set<WasteEntry>();
    public DbSet<ManufacturingBom> ManufacturingBoms => Set<ManufacturingBom>();
    public DbSet<ManufacturingBomLine> ManufacturingBomLines => Set<ManufacturingBomLine>();
    public DbSet<ManufacturingOrder> ManufacturingOrders => Set<ManufacturingOrder>();
    public DbSet<ManufacturingOrderLine> ManufacturingOrderLines => Set<ManufacturingOrderLine>();
    public DbSet<ItemLot> ItemLots => Set<ItemLot>();

    public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();
    public DbSet<QrOrderRequest> QrOrderRequests => Set<QrOrderRequest>();
    public DbSet<RestaurantReservation> RestaurantReservations => Set<RestaurantReservation>();
    public DbSet<RestaurantOrder> RestaurantOrders => Set<RestaurantOrder>();
    public DbSet<LoyaltyMember> LoyaltyMembers => Set<LoyaltyMember>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    public DbSet<RestaurantOrderLine> RestaurantOrderLines => Set<RestaurantOrderLine>();
    public DbSet<MenuRecipeLine> MenuRecipeLines => Set<MenuRecipeLine>();
    public DbSet<DeliverySettlementImport> DeliverySettlementImports => Set<DeliverySettlementImport>();
    public DbSet<DeliverySettlementLine> DeliverySettlementLines => Set<DeliverySettlementLine>();
    public DbSet<DeliveryPlatformItemMapping> DeliveryPlatformItemMappings => Set<DeliveryPlatformItemMapping>();
    public DbSet<DeliveryWebhookEvent> DeliveryWebhookEvents => Set<DeliveryWebhookEvent>();
    public DbSet<DeliveryPlatformCredential> DeliveryPlatformCredentials => Set<DeliveryPlatformCredential>();
    public DbSet<WhatsAppCredential> WhatsAppCredentials => Set<WhatsAppCredential>();
    public DbSet<CashierShift> CashierShifts => Set<CashierShift>();

    public DbSet<ExpenseCapture> ExpenseCaptures => Set<ExpenseCapture>();
    public DbSet<ExpenseCaptureMessage> ExpenseCaptureMessages => Set<ExpenseCaptureMessage>();
    public DbSet<BankStatementImport> BankStatementImports => Set<BankStatementImport>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();

    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<DeferralSchedule> DeferralSchedules => Set<DeferralSchedule>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanInstallment> LoanInstallments => Set<LoanInstallment>();
    public DbSet<CustomerFollowUp> CustomerFollowUps => Set<CustomerFollowUp>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<SalesInvoiceLine> SalesInvoiceLines => Set<SalesInvoiceLine>();
    public DbSet<SalesPayment> SalesPayments => Set<SalesPayment>();
    public DbSet<SalesInstallmentLine> SalesInstallmentLines => Set<SalesInstallmentLine>();
    public DbSet<SalesNote> SalesNotes => Set<SalesNote>();
    public DbSet<SalesNoteLine> SalesNoteLines => Set<SalesNoteLine>();
    public DbSet<SalesQuotation> SalesQuotations => Set<SalesQuotation>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderLine> WorkOrderLines => Set<WorkOrderLine>();
    public DbSet<WorkOrderEvent> WorkOrderEvents => Set<WorkOrderEvent>();
    public DbSet<CustomerPortalLink> CustomerPortalLinks => Set<CustomerPortalLink>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<RecurringInvoice> RecurringInvoices => Set<RecurringInvoice>();
    public DbSet<RecurringInvoiceLine> RecurringInvoiceLines => Set<RecurringInvoiceLine>();
    public DbSet<RecurringInvoiceDue> RecurringInvoiceDues => Set<RecurringInvoiceDue>();
    public DbSet<RomaERP.Domain.Purchasing.PurchaseNote> PurchaseNotes => Set<RomaERP.Domain.Purchasing.PurchaseNote>();
    public DbSet<RomaERP.Domain.Purchasing.PurchaseNoteLine> PurchaseNoteLines => Set<RomaERP.Domain.Purchasing.PurchaseNoteLine>();
    public DbSet<SalesQuotationLine> SalesQuotationLines => Set<SalesQuotationLine>();
    public DbSet<RomaERP.Domain.Purchasing.PurchaseOrder> PurchaseOrders => Set<RomaERP.Domain.Purchasing.PurchaseOrder>();
    public DbSet<RomaERP.Domain.Purchasing.PurchaseOrderLine> PurchaseOrderLines => Set<RomaERP.Domain.Purchasing.PurchaseOrderLine>();

    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<PurchaseInvoice> PurchaseInvoices => Set<PurchaseInvoice>();
    public DbSet<PendingPurchaseInvoice> PendingPurchaseInvoices => Set<PendingPurchaseInvoice>();
    public DbSet<RomaERP.Domain.Integration.IntegrationApiKey> IntegrationApiKeys => Set<RomaERP.Domain.Integration.IntegrationApiKey>();
    public DbSet<RomaERP.Domain.Integration.IntegrationInboxItem> IntegrationInboxItems => Set<RomaERP.Domain.Integration.IntegrationInboxItem>();
    public DbSet<PurchaseInvoiceLine> PurchaseInvoiceLines => Set<PurchaseInvoiceLine>();
    public DbSet<PurchasePayment> PurchasePayments => Set<PurchasePayment>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<RomaERP.Domain.Assistant.AiUsageCounter> AiUsageCounters => Set<RomaERP.Domain.Assistant.AiUsageCounter>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var auditEntries = BuildAuditEntries();
        if (auditEntries.Count > 0) AuditLogs.AddRange(auditEntries);
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        var auditEntries = BuildAuditEntries();
        if (auditEntries.Count > 0) AuditLogs.AddRange(auditEntries);
        return base.SaveChanges();
    }

    /// <summary>Turns pending changes into AuditLog rows before they're saved — soft-deletes (IsDeleted flipping
    /// to true) are recorded as Deleted rather than Updated, since this app never physically removes rows.</summary>
    private List<AuditLog> BuildAuditEntries()
    {
        var entries = new List<AuditLog>();
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog) continue;
            // Survey answers must stay anonymous: logging who created each row would tie an answer back to the person.
            if (entry.Entity is SurveyResponse or SurveyAnswer) continue;
            if (entry.Entity is not (BaseEntity or ApplicationUser)) continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var idProperty = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Id");
            var entityId = idProperty?.CurrentValue?.ToString() ?? string.Empty;

            AuditAction action;
            Dictionary<string, object?> changes = new();

            if (entry.State == EntityState.Added)
            {
                action = AuditAction.Created;
                foreach (var prop in entry.Properties.Where(p => !AuditExcludedProperties.Contains(p.Metadata.Name)))
                    changes[prop.Metadata.Name] = prop.CurrentValue;
            }
            else if (entry.State == EntityState.Deleted)
            {
                action = AuditAction.Deleted;
                foreach (var prop in entry.Properties.Where(p => !AuditExcludedProperties.Contains(p.Metadata.Name)))
                    changes[prop.Metadata.Name] = prop.OriginalValue;
            }
            else
            {
                var softDeleted = entry.Properties.Any(p =>
                    p.Metadata.Name == "IsDeleted" && p.IsModified && Equals(p.CurrentValue, true));
                action = softDeleted ? AuditAction.Deleted : AuditAction.Updated;

                foreach (var prop in entry.Properties.Where(p => p.IsModified && !AuditExcludedProperties.Contains(p.Metadata.Name)))
                    changes[prop.Metadata.Name] = new { old = prop.OriginalValue, @new = prop.CurrentValue };

                if (changes.Count == 0) continue;
            }

            entries.Add(new AuditLog
            {
                EntityName = entry.Entity.GetType().Name,
                EntityId = entityId,
                Action = action,
                UserId = _currentUser?.UserId,
                UserName = _currentUser?.UserName,
                OccurredAtUtc = now,
                Changes = JsonSerializer.Serialize(changes),
            });
        }

        return entries;
    }
}
