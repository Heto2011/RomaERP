using Microsoft.EntityFrameworkCore;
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

namespace RomaERP.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<ExchangeRate> ExchangeRates { get; }
    DbSet<Budget> Budgets { get; }
    DbSet<BankFeedTransaction> BankFeedTransactions { get; }
    DbSet<CostCenter> CostCenters { get; }
    DbSet<ManualProfitEntry> ManualProfitEntries { get; }
    DbSet<FiscalYear> FiscalYears { get; }
    DbSet<FiscalPeriod> FiscalPeriods { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<JournalEntryLine> JournalEntryLines { get; }
    DbSet<FixedAsset> FixedAssets { get; }
    DbSet<DepreciationRun> DepreciationRuns { get; }
    DbSet<DeferralSchedule> DeferralSchedules { get; }
    DbSet<Loan> Loans { get; }
    DbSet<LoanInstallment> LoanInstallments { get; }
    DbSet<DepreciationRunLine> DepreciationRunLines { get; }

    DbSet<Department> Departments { get; }
    DbSet<Position> Positions { get; }
    DbSet<Employee> Employees { get; }
    DbSet<SalaryComponent> SalaryComponents { get; }
    DbSet<EmployeeSalaryComponent> EmployeeSalaryComponents { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<PayrollRunLine> PayrollRunLines { get; }
    DbSet<EmployeeDebt> EmployeeDebts { get; }
    DbSet<EmployeeDebtDeduction> EmployeeDebtDeductions { get; }
    DbSet<WorkLocation> WorkLocations { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<EmployeeRequest> EmployeeRequests { get; }
    DbSet<EmployeeContract> EmployeeContracts { get; }
    DbSet<WorkShift> WorkShifts { get; }
    DbSet<JobPosting> JobPostings { get; }
    DbSet<Candidate> Candidates { get; }
    DbSet<ExpensePolicy> ExpensePolicies { get; }
    DbSet<RecurringExpense> RecurringExpenses { get; }
    DbSet<AssistantChatSession> AssistantChatSessions { get; }
    DbSet<AssistantActionLog> AssistantActionLogs { get; }
    DbSet<ReviewCycle> ReviewCycles { get; }
    DbSet<ReviewAssignment> ReviewAssignments { get; }
    DbSet<Survey> Surveys { get; }
    DbSet<SurveyQuestion> SurveyQuestions { get; }
    DbSet<SurveyResponse> SurveyResponses { get; }
    DbSet<SurveyAnswer> SurveyAnswers { get; }
    DbSet<SurveyParticipation> SurveyParticipations { get; }
    DbSet<ShiftAssignment> ShiftAssignments { get; }

    DbSet<ItemCategory> ItemCategories { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<Item> Items { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<RomaERP.Domain.Inventory.StockTransfer> StockTransfers { get; }
    DbSet<RomaERP.Domain.Inventory.StockAdjustment> StockAdjustments { get; }
    DbSet<RomaERP.Domain.Inventory.ManufacturingSite> ManufacturingSites { get; }
    DbSet<RomaERP.Domain.Inventory.BranchItemMinimum> BranchItemMinimums { get; }
    DbSet<RomaERP.Domain.Inventory.StockTransferLine> StockTransferLines { get; }
    DbSet<PhysicalStockCount> PhysicalStockCounts { get; }
    DbSet<WasteEntry> WasteEntries { get; }
    DbSet<ManufacturingBom> ManufacturingBoms { get; }
    DbSet<ManufacturingBomLine> ManufacturingBomLines { get; }
    DbSet<ManufacturingOrder> ManufacturingOrders { get; }
    DbSet<ManufacturingOrderLine> ManufacturingOrderLines { get; }
    DbSet<ItemLot> ItemLots { get; }

    DbSet<RestaurantTable> RestaurantTables { get; }
    DbSet<QrOrderRequest> QrOrderRequests { get; }
    DbSet<RestaurantReservation> RestaurantReservations { get; }
    DbSet<RestaurantOrder> RestaurantOrders { get; }
    DbSet<LoyaltyMember> LoyaltyMembers { get; }
    DbSet<LoyaltyTransaction> LoyaltyTransactions { get; }
    DbSet<RestaurantOrderLine> RestaurantOrderLines { get; }
    DbSet<MenuRecipeLine> MenuRecipeLines { get; }
    DbSet<DeliverySettlementImport> DeliverySettlementImports { get; }
    DbSet<DeliverySettlementLine> DeliverySettlementLines { get; }
    DbSet<DeliveryPlatformItemMapping> DeliveryPlatformItemMappings { get; }
    DbSet<DeliveryWebhookEvent> DeliveryWebhookEvents { get; }
    DbSet<DeliveryPlatformCredential> DeliveryPlatformCredentials { get; }
    DbSet<WhatsAppCredential> WhatsAppCredentials { get; }
    DbSet<CashierShift> CashierShifts { get; }

    DbSet<ExpenseCapture> ExpenseCaptures { get; }
    DbSet<ExpenseCaptureMessage> ExpenseCaptureMessages { get; }
    DbSet<BankStatementImport> BankStatementImports { get; }
    DbSet<BankStatementLine> BankStatementLines { get; }

    DbSet<CompanySettings> CompanySettings { get; }

    DbSet<Customer> Customers { get; }
    DbSet<CustomerFollowUp> CustomerFollowUps { get; }
    DbSet<SalesInvoice> SalesInvoices { get; }
    DbSet<SalesInvoiceLine> SalesInvoiceLines { get; }
    DbSet<SalesPayment> SalesPayments { get; }
    DbSet<SalesInstallmentLine> SalesInstallmentLines { get; }
    DbSet<SalesNote> SalesNotes { get; }
    DbSet<SalesNoteLine> SalesNoteLines { get; }
    DbSet<SalesQuotation> SalesQuotations { get; }
    DbSet<WorkOrder> WorkOrders { get; }
    DbSet<WorkOrderLine> WorkOrderLines { get; }
    DbSet<WorkOrderEvent> WorkOrderEvents { get; }
    DbSet<CustomerPortalLink> CustomerPortalLinks { get; }
    DbSet<SalesOrder> SalesOrders { get; }
    DbSet<SalesOrderLine> SalesOrderLines { get; }
    DbSet<RecurringInvoice> RecurringInvoices { get; }
    DbSet<RecurringInvoiceLine> RecurringInvoiceLines { get; }
    DbSet<RecurringInvoiceDue> RecurringInvoiceDues { get; }
    DbSet<RomaERP.Domain.Purchasing.PurchaseNote> PurchaseNotes { get; }
    DbSet<RomaERP.Domain.Purchasing.PurchaseNoteLine> PurchaseNoteLines { get; }
    DbSet<SalesQuotationLine> SalesQuotationLines { get; }
    DbSet<RomaERP.Domain.Purchasing.PurchaseOrder> PurchaseOrders { get; }
    DbSet<RomaERP.Domain.Purchasing.PurchaseOrderLine> PurchaseOrderLines { get; }

    DbSet<Vendor> Vendors { get; }
    DbSet<PurchaseInvoice> PurchaseInvoices { get; }
    DbSet<PendingPurchaseInvoice> PendingPurchaseInvoices { get; }
    DbSet<RomaERP.Domain.Integration.IntegrationApiKey> IntegrationApiKeys { get; }
    DbSet<RomaERP.Domain.Integration.IntegrationInboxItem> IntegrationInboxItems { get; }
    DbSet<PurchaseInvoiceLine> PurchaseInvoiceLines { get; }
    DbSet<PurchasePayment> PurchasePayments { get; }

    DbSet<AuditLog> AuditLogs { get; }
    DbSet<LoginHistory> LoginHistories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Ids of accounts that anything else points to (journal lines, item/bank/category settings...). <c>Complete</c> is false when that
    /// could not be established, in which case the caller must treat every account as in use.</summary>
    Task<(HashSet<Guid> Ids, bool Complete)> GetAccountIdsInUseAsync(CancellationToken cancellationToken = default);
}
