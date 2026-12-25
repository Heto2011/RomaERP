import { apiClient, systemApiClient } from "./client";
import type {
  Account,
  GeneralLedger,
  PartnerStatement,
  TenantActivity,
  AppUser,
  BalanceSheet,
  CostCenterAnalysis,
  VatSummary,
  CashFlowStatement,
  CashFlowIntelligence,
  LaborReport,
  ItemProfitabilityReport,
  CustomerProfitabilityReport,
  SalesChannelProfitabilityReport,
  ManualProfitDimension,
  ManualProfitEntry,
  CreateManualProfitEntry,
  UpdateManualProfitEntry,
  StockValuationReport,
  InventoryMovementReport,
  PurchasePriceVarianceReport,
  InvoiceScanResult,
  ReorderSuggestionReport,
  RecipeCostReport,
  WasteAnalysisReport,
  AlertsReport,
  WhatsAppStatus,
  SaveWhatsAppCredentialInput,
  WhatsAppSendResult,
  ProvisionTenantRequest,
  Tenant,
  DataDeletionRequest,
  DataDeletionRecord,
  MarketingPageView,
  MarketingPageViewStats,
  BankTransferInfo,
  Usage,
  SubscriptionPlan,
  TenantSubscription,
  SubscriptionInvoice,
  BillingRunResult,
  ManufacturingBom,
  SetManufacturingBomInput,
  ManufacturingOrder,
  CreateManufacturingOrderInput,
  ItemLot,
  ExpiringLot,
  AuditLogEntry,
  LoginHistoryEntry,
  TrialSignupRequest,
  TrialSignupResponse,
  PhysicalStockCountEntry,
  CreatePhysicalStockCount,
  WasteEntryRecord,
  CreateWasteEntry,
  HiddenProfitReport,
  ForecastReport,
  DeliverySettlementImportResult,
  DeliveryReconciliationReport,
  CashierShift,
  OpenCashierShiftInput,
  CloseCashierShiftInput,
  BankStatementImportResult,
  BankStatementLine,
  BankFeedTransaction,
  BankFeedReconciliationSummary,
  ImportBankFeedCsvResult,
  SyncLiveBankFeedResult,
  BankFeedProviderStatus,
  WorkLocation,
  SaveWorkLocationInput,
  AttendanceRecord,
  EmployeeRequest,
  CreateEmployeeRequestInput,
  DecideEmployeeRequestInput,
  LeaveBalance,
  CalendarEntry,
  PayrollSettings,
  EmployeeContract,
  CreateEmployeeContractInput,
  EmployeeContractStatus,
  DeliveryPlatformStatus,
  DeliveryWebhookEvent,
  SupportTicket,
  SupportTicketSummary,
  SupportTicketStatus,
  DeliveryPlatformItemMapping,
  SaveDeliveryPlatformItemMappingInput,
  SaveDeliveryPlatformCredentialInput,
  ProductScope,
  TransferUserRequest,
  TransferUserResult,
  ResetSystemUserPasswordRequest,
  ChatTurnResponse,
  CompanySettingsLookup,
  CostCenterLookup,
  ExchangeRate,
  SetExchangeRateInput,
  BudgetLine,
  SetBudgetLineInput,
  BudgetVsActualReport,
  CreateCustomerInput,
  UpdateCustomerInput,
  UpdateVendorInput,
  CreatePurchaseInvoiceInput,
  CreateDepreciationRunInput,
  CreateFixedAssetInput,
  CreateSalesInvoiceInput,
  CreateSalesNoteInput,
  CreateUserInput,
  CreateVendorInput,
  Customer,
  CustomerAging,
  Department,
  DepreciationRun,
  EInvoiceNoteStatusDto,
  EInvoiceStatusDto,
  EInvoicingSettings,
  Employee,
  FixedAsset,
  ExpenseCapture,
  ExpensePolicy,
  FiscalPeriod,
  FiscalYearDetail,
  IncomeStatement,
  Item,
  ItemCategory,
  JournalEntry,
  MyPayslip,
  PayrollRun,
  Position,
  PurchaseInvoice,
  RecordPurchasePaymentInput,
  ReceiveInventoryPurchaseInput,
  InventoryReceipt,
  RecordSalesPaymentInput,
  SalaryComponent,
  EmployeeSalaryComponentAssignment,
  SalesInvoice,
  SalesNote,
  StockMovement,
  SaveZatcaOnboardingDetailsInput,
  TrialBalanceLine,
  UpdateEInvoicingSettingsInput,
  Vendor,
  VendorAging,
  Warehouse,
  ZatcaOnboardingStatus,
  RestaurantTable,
  CreateRestaurantTableInput,
  RestaurantTableStatus,
  MenuItem,
  RecipeLine,
  SetMenuItemInput,
  RestaurantOrder,
  CreateRestaurantOrderInput,
  AddOrderLineInput,
  BillOrderInput,
  VoidOrderInput,
  SetLineDiscountInput,
  SetOrderDiscountInput,
  SetLineKitchenStatusInput,
  SplitOrderInput,
  MoveOrderTableInput,
  MergeOrdersInput,
  SplitOrderResult,
  WorkShift,
  RosterEntry,
  JobPosting,
  Candidate,
  PublicJob,
  ReviewCycle,
  ReviewAssignment,
  ReviewSubjectResult,
  Survey,
  SurveyResults,
  SetOrderLoyaltyInput,
  OfflineOrderInput,
  OfflineOrderResult,
  LoyaltySettings,
  LoyaltyMember,
  LoyaltyMemberDetail,
  Reservation,
  ReservationStatus,
  SaveReservationInput,
  SeatReservationInput,
  SeatReservationResult,
  MenuImportRow,
  MenuImportResult,
  MenuScanResult,
  BusinessType,
  AiUsageOverview,
  RecurringExpense,
} from "./types";

export const AuthApi = {
  forgotPassword: (companyCode: string, email: string) =>
    apiClient.post<{ message: string }>("/auth/forgot-password", { email }, { headers: { "X-Company-Code": companyCode } }),
  resetPassword: (companyCode: string, email: string, token: string, newPassword: string) =>
    apiClient.post<{ message: string }>("/auth/reset-password", { email, token, newPassword }, { headers: { "X-Company-Code": companyCode } }),
  login: (companyCode: string, email: string, password: string) =>
    apiClient.post<{ token: string; email: string; fullName: string; roles: string[]; modules: string[]; productScope: ProductScope; businessTypes: BusinessType }>(
      "/auth/login",
      { email, password },
      { headers: { "X-Company-Code": companyCode } }
    ),
  posPinLogin: (companyCode: string, pin: string) =>
    apiClient.post<{ token: string; email: string; fullName: string; roles: string[]; modules: string[]; productScope: ProductScope; businessTypes: BusinessType }>(
      "/auth/pos-pin-login",
      { pin },
      { headers: { "X-Company-Code": companyCode } }
    ),
};

export const AccountsApi = {
  getTree: () => apiClient.get<Account[]>("/accounts/tree"),
  getAll: () => apiClient.get<Account[]>("/accounts"),
  create: (data: Partial<Account>) => apiClient.post<Account>("/accounts", data),
  update: (id: string, data: Partial<Account>) => apiClient.put<Account>(`/accounts/${id}`, data),
  remove: (id: string) => apiClient.delete(`/accounts/${id}`),
};

export const CustomerFollowUpsApi = {
  overdue: () => apiClient.get<import("./types").OverdueCustomer[]>("/customer-followups/overdue"),
  add: (data: { customerId: string; followUpDate: string; method: string; note?: string; promisedPayDate?: string }) =>
    apiClient.post("/customer-followups", data),
  emailReminder: (customerId: string) =>
    apiClient.post<{ sent: boolean; message: string | null }>(`/customer-followups/${customerId}/email-reminder`),
};

export const DeferralsApi = {
  getAll: () => apiClient.get<import("./types").DeferralSchedule[]>("/deferrals"),
  create: (data: {
    kind: number;
    description: string;
    totalAmount: number;
    entryDate: string;
    startMonth: string;
    months: number;
    targetAccountId: string;
    settlementAccountId: string;
  }) => apiClient.post("/deferrals", data),
  run: () => apiClient.post<{ entriesPosted: number; amountReleased: number; skipped: string[] }>("/deferrals/run"),
  cancel: (id: string) => apiClient.post(`/deferrals/${id}/cancel`),
};

export const LoansApi = {
  getAll: () => apiClient.get<import("./types").Loan[]>("/loans"),
  create: (data: {
    description: string;
    lender?: string;
    principal: number;
    annualInterestPercent: number;
    termMonths: number;
    disbursementDate: string;
    firstInstallmentDate: string;
    loanAccountId: string;
    bankAccountId: string;
  }) => apiClient.post("/loans", data),
  settle: (loanId: string, paymentDate: string, extraCharge: number) =>
    apiClient.post(`/loans/${loanId}/settle`, { paymentDate, extraCharge }),
  payInstallment: (installmentId: string, paymentDate: string) =>
    apiClient.post(`/loans/installments/${installmentId}/pay`, { paymentDate }),
};

export const JournalEntriesApi = {
  getAll: () => apiClient.get<JournalEntry[]>("/journalentries"),
  getById: (id: string) => apiClient.get<JournalEntry>(`/journalentries/${id}`),
  create: (data: unknown) => apiClient.post<JournalEntry>("/journalentries", data),
  post: (id: string) => apiClient.post<JournalEntry>(`/journalentries/${id}/post`),
  reverse: (id: string) => apiClient.post<JournalEntry>(`/journalentries/${id}/reverse`),
  trialBalance: (asOfDate?: string) =>
    apiClient.get<TrialBalanceLine[]>("/journalentries/trial-balance", {
      params: asOfDate ? { asOfDate } : undefined,
    }),
};

export const ExchangeRatesApi = {
  getAll: () => apiClient.get<ExchangeRate[]>("/exchange-rates"),
  set: (data: SetExchangeRateInput) => apiClient.post<ExchangeRate>("/exchange-rates", data),
  track: (currencyCode: string) => apiClient.post<ExchangeRate>("/exchange-rates/track", { currencyCode }),
  refresh: () => apiClient.post("/exchange-rates/refresh"),
};

export const BudgetsApi = {
  getLines: (fiscalYearId: string) => apiClient.get<BudgetLine[]>(`/budgets/fiscal-years/${fiscalYearId}/lines`),
  setLine: (data: SetBudgetLineInput) => apiClient.post<BudgetLine>("/budgets/lines", data),
  getVsActual: (fiscalYearId: string) => apiClient.get<BudgetVsActualReport>(`/budgets/fiscal-years/${fiscalYearId}/vs-actual`),
};

export const LookupsApi = {
  fiscalPeriods: () => apiClient.get<FiscalPeriod[]>("/lookups/fiscal-periods"),
  costCenters: () => apiClient.get<CostCenterLookup[]>("/lookups/cost-centers"),
  companySettings: () => apiClient.get<CompanySettingsLookup>("/lookups/company-settings"),
};

export const FixedAssetsApi = {
  getAll: () => apiClient.get<FixedAsset[]>("/fixedassets"),
  getById: (id: string) => apiClient.get<FixedAsset>(`/fixedassets/${id}`),
  create: (data: CreateFixedAssetInput) => apiClient.post<FixedAsset>("/fixedassets", data),
};

export const DepreciationApi = {
  getAll: () => apiClient.get<DepreciationRun[]>("/depreciation"),
  getById: (id: string) => apiClient.get<DepreciationRun>(`/depreciation/${id}`),
  create: (data: CreateDepreciationRunInput) => apiClient.post<DepreciationRun>("/depreciation", data),
  post: (id: string) => apiClient.post<DepreciationRun>(`/depreciation/${id}/post`),
};

export const DepartmentsApi = {
  getAll: () => apiClient.get<Department[]>("/departments"),
  create: (data: Partial<Department>) => apiClient.post<Department>("/departments", data),
  update: (id: string, data: Partial<Department>) => apiClient.put<Department>(`/departments/${id}`, data),
  remove: (id: string) => apiClient.delete(`/departments/${id}`),
};

export const PositionsApi = {
  getAll: () => apiClient.get<Position[]>("/positions"),
  create: (data: Partial<Position>) => apiClient.post<Position>("/positions", data),
  update: (id: string, data: Partial<Position>) => apiClient.put<Position>(`/positions/${id}`, data),
  remove: (id: string) => apiClient.delete(`/positions/${id}`),
};

export const PerformanceApi = {
  getCycles: () => apiClient.get<ReviewCycle[]>("/performance/cycles"),
  createCycle: (data: Partial<ReviewCycle>) => apiClient.post<ReviewCycle>("/performance/cycles", data),
  updateCycle: (id: string, data: Partial<ReviewCycle>) => apiClient.put<ReviewCycle>(`/performance/cycles/${id}`, data),
  setStatus: (id: string, status: number) => apiClient.post<ReviewCycle>(`/performance/cycles/${id}/status`, null, { params: { status } }),
  getAssignments: (id: string) => apiClient.get<ReviewAssignment[]>(`/performance/cycles/${id}/assignments`),
  addAssignments: (id: string, subjectEmployeeId: string, reviewers: { reviewerEmployeeId: string; relationship: number }[]) =>
    apiClient.post<number>(`/performance/cycles/${id}/assignments`, { subjectEmployeeId, reviewers }),
  addSelfReviews: (id: string) => apiClient.post<number>(`/performance/cycles/${id}/self-reviews`),
  deleteAssignment: (id: string) => apiClient.delete(`/performance/assignments/${id}`),
  getResults: (id: string) => apiClient.get<ReviewSubjectResult[]>(`/performance/cycles/${id}/results`),
  mine: () => apiClient.get<ReviewAssignment[]>("/performance/mine"),
  submit: (id: string, ratings: Record<string, number>, comments: string | null) =>
    apiClient.post<ReviewAssignment>(`/performance/assignments/${id}/submit`, { ratings, comments }),
};

export const SurveysApi = {
  getAll: () => apiClient.get<Survey[]>("/surveys"),
  create: (data: Partial<Survey>) => apiClient.post<Survey>("/surveys", data),
  update: (id: string, data: Partial<Survey>) => apiClient.put<Survey>(`/surveys/${id}`, data),
  setStatus: (id: string, status: number) => apiClient.post<Survey>(`/surveys/${id}/status`, null, { params: { status } }),
  remove: (id: string) => apiClient.delete(`/surveys/${id}`),
  results: (id: string) => apiClient.get<SurveyResults>(`/surveys/${id}/results`),
  open: () => apiClient.get<Survey[]>("/surveys/open"),
  respond: (id: string, answers: { questionId: string; numberValue?: number | null; textValue?: string | null }[]) =>
    apiClient.post(`/surveys/${id}/respond`, { answers }),
};

export const RecruitmentApi = {
  getJobs: () => apiClient.get<JobPosting[]>("/recruitment/jobs"),
  createJob: (data: Partial<JobPosting>) => apiClient.post<JobPosting>("/recruitment/jobs", data),
  updateJob: (id: string, data: Partial<JobPosting>) => apiClient.put<JobPosting>(`/recruitment/jobs/${id}`, data),
  deleteJob: (id: string) => apiClient.delete(`/recruitment/jobs/${id}`),
  getCandidates: (jobId?: string) => apiClient.get<Candidate[]>("/recruitment/candidates", { params: { jobId } }),
  addCandidate: (data: { jobPostingId: string; fullName: string; email: string; phone?: string | null; resumeText: string; coverNote?: string | null }) =>
    apiClient.post<Candidate>("/recruitment/candidates", data),
  updateCandidate: (id: string, data: { stage: number; notes: string | null; interviewAtUtc: string | null }) =>
    apiClient.put<Candidate>(`/recruitment/candidates/${id}`, data),
  deleteCandidate: (id: string) => apiClient.delete(`/recruitment/candidates/${id}`),
  screen: (id: string) => apiClient.post<Candidate>(`/recruitment/candidates/${id}/screen`),
};

/** The public careers page: no login, so the company is named explicitly on every call. */
export const CareersApi = {
  getJobs: (companyCode: string) => systemApiClient.get<PublicJob[]>("/careers/jobs", { headers: { "X-Company-Code": companyCode } }),
  getJob: (companyCode: string, id: string) => systemApiClient.get<PublicJob>(`/careers/jobs/${id}`, { headers: { "X-Company-Code": companyCode } }),
  apply: (companyCode: string, id: string, data: { fullName: string; email: string; phone: string | null; resumeText: string; coverNote: string | null; website: string }) =>
    systemApiClient.post(`/careers/jobs/${id}/apply`, data, { headers: { "X-Company-Code": companyCode } }),
};

export const ShiftsApi = {
  getAll: () => apiClient.get<WorkShift[]>("/shifts"),
  create: (data: Partial<WorkShift>) => apiClient.post<WorkShift>("/shifts", data),
  update: (id: string, data: Partial<WorkShift>) => apiClient.put<WorkShift>(`/shifts/${id}`, data),
  remove: (id: string) => apiClient.delete(`/shifts/${id}`),
  roster: (from: string, to: string) => apiClient.get<RosterEntry[]>("/shifts/roster", { params: { from, to } }),
  setAssignment: (employeeId: string, date: string, shiftId: string | null) => apiClient.put("/shifts/roster", { employeeId, date, shiftId }),
  copyWeek: (fromStart: string, toStart: string) => apiClient.post<number>("/shifts/roster/copy-week", { fromStart, toStart }),
  mine: (from: string, to: string) => apiClient.get<RosterEntry[]>("/shifts/mine", { params: { from, to } }),
};

export const EmployeesApi = {
  getAll: () => apiClient.get<Employee[]>("/employees"),
  getById: (id: string) => apiClient.get<Employee>(`/employees/${id}`),
  getMyProfile: () => apiClient.get<Employee>("/employees/me"),
  createMyProfile: () => apiClient.post<Employee>("/employees/me"),
  create: (data: Partial<Employee>) => apiClient.post<Employee>("/employees", data),
  update: (id: string, data: Partial<Employee>) => apiClient.put<Employee>(`/employees/${id}`, data),
  remove: (id: string) => apiClient.delete(`/employees/${id}`),
  uploadFacePhoto: (id: string, file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiClient.post<Employee>(`/employees/${id}/face-photo`, formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
};

export const WorkLocationsApi = {
  getAll: () => apiClient.get<WorkLocation[]>("/work-locations"),
  create: (data: SaveWorkLocationInput) => apiClient.post<WorkLocation>("/work-locations", data),
  update: (id: string, data: SaveWorkLocationInput) => apiClient.put<WorkLocation>(`/work-locations/${id}`, data),
  remove: (id: string) => apiClient.delete(`/work-locations/${id}`),
};

export const AttendanceApi = {
  checkIn: (latitude: number, longitude: number, selfie: Blob | null) => {
    const formData = new FormData();
    formData.append("latitude", String(latitude));
    formData.append("longitude", String(longitude));
    if (selfie) formData.append("selfie", selfie, "selfie.jpg");
    return apiClient.post<AttendanceRecord>("/attendance/check-in", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  checkOut: (latitude: number, longitude: number, selfie: Blob | null) => {
    const formData = new FormData();
    formData.append("latitude", String(latitude));
    formData.append("longitude", String(longitude));
    if (selfie) formData.append("selfie", selfie, "selfie.jpg");
    return apiClient.post<AttendanceRecord>("/attendance/check-out", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  getMine: (from?: string, to?: string) =>
    apiClient.get<AttendanceRecord[]>(`/attendance/mine${from || to ? `?${new URLSearchParams({ ...(from ? { from } : {}), ...(to ? { to } : {}) })}` : ""}`),
  getAll: (from?: string, to?: string, employeeId?: string) =>
    apiClient.get<AttendanceRecord[]>(
      `/attendance?${new URLSearchParams({ ...(from ? { from } : {}), ...(to ? { to } : {}), ...(employeeId ? { employeeId } : {}) })}`
    ),
};

export const EmployeeRequestsApi = {
  create: (data: CreateEmployeeRequestInput) => apiClient.post<EmployeeRequest>("/employee-requests", data),
  getMine: () => apiClient.get<EmployeeRequest[]>("/employee-requests/mine"),
  getPending: () => apiClient.get<EmployeeRequest[]>("/employee-requests/pending"),
  getAll: () => apiClient.get<EmployeeRequest[]>("/employee-requests"),
  decide: (id: string, data: DecideEmployeeRequestInput) => apiClient.post<EmployeeRequest>(`/employee-requests/${id}/decide`, data),
  getMyLeaveBalance: () => apiClient.get<LeaveBalance>("/employee-requests/my-leave-balance"),
  getCalendar: (from: string, to: string) => apiClient.get<CalendarEntry[]>("/employee-requests/calendar", { params: { from, to } }),
};

export const EmployeeContractsApi = {
  getAll: () => apiClient.get<EmployeeContract[]>("/employee-contracts"),
  getForEmployee: (employeeId: string) => apiClient.get<EmployeeContract[]>(`/employee-contracts/employee/${employeeId}`),
  create: (data: CreateEmployeeContractInput) => apiClient.post<EmployeeContract>("/employee-contracts", data),
  updateStatus: (id: string, status: EmployeeContractStatus) =>
    apiClient.put<EmployeeContract>(`/employee-contracts/${id}/status`, { status }),
  remove: (id: string) => apiClient.delete(`/employee-contracts/${id}`),
  uploadFile: (id: string, file: File) => {
    const body = new FormData();
    body.append("file", file);
    return apiClient.post(`/employee-contracts/${id}/file`, body, { headers: { "Content-Type": "multipart/form-data" } });
  },
  downloadFile: (id: string) => apiClient.get<Blob>(`/employee-contracts/${id}/file`, { responseType: "blob" }),
  removeFile: (id: string) => apiClient.delete(`/employee-contracts/${id}/file`),
};

export const SalaryComponentsApi = {
  getAll: () => apiClient.get<SalaryComponent[]>("/salarycomponents"),
  create: (data: Partial<SalaryComponent>) => apiClient.post<SalaryComponent>("/salarycomponents", data),
  getForEmployee: (employeeId: string) =>
    apiClient.get<EmployeeSalaryComponentAssignment[]>(`/salarycomponents/employees/${employeeId}`),
  assign: (employeeId: string, salaryComponentId: string, value: number) =>
    apiClient.post(`/salarycomponents/employees/${employeeId}/assign`, { salaryComponentId, value }),
  remove: (employeeId: string, salaryComponentId: string) =>
    apiClient.delete(`/salarycomponents/employees/${employeeId}/${salaryComponentId}`),
};

export const PayrollApi = {
  getAll: () => apiClient.get<PayrollRun[]>("/payroll"),
  getById: (id: string) => apiClient.get<PayrollRun>(`/payroll/${id}`),
  getMyPayslips: () => apiClient.get<MyPayslip[]>("/payroll/me"),
  create: (data: unknown) => apiClient.post<PayrollRun>("/payroll", data),
  approve: (id: string) => apiClient.post<PayrollRun>(`/payroll/${id}/approve`),
  post: (id: string) => apiClient.post<PayrollRun>(`/payroll/${id}/post`),
  revertToDraft: (id: string) => apiClient.post<PayrollRun>(`/payroll/${id}/revert-to-draft`),
  remove: (id: string) => apiClient.delete(`/payroll/${id}`),
  updateLine: (id: string, employeeId: string, data: { totalAllowances: number; totalDeductions: number }) =>
    apiClient.put<PayrollRun>(`/payroll/${id}/lines/${employeeId}`, data),
  downloadPayslip: (runId: string, employeeId: string, lang: string) =>
    apiClient.get<Blob>(`/payroll/${runId}/payslip/${employeeId}`, { params: { lang }, responseType: "blob" }),
  downloadMyPayslip: (runId: string, lang: string) =>
    apiClient.get<Blob>(`/payroll/me/${runId}/pdf`, { params: { lang }, responseType: "blob" }),
  downloadUkSummary: (id: string) => apiClient.get<Blob>(`/payroll/${id}/uk-summary`, { responseType: "blob" }),
  getSettings: () => apiClient.get<PayrollSettings>("/payroll/settings"),
  updateSettings: (data: PayrollSettings) => apiClient.put<PayrollSettings>("/payroll/settings", data),
};

export const ExpensePoliciesApi = {
  getAll: () => apiClient.get<ExpensePolicy[]>("/expense-policies"),
  create: (data: Partial<ExpensePolicy>) => apiClient.post<ExpensePolicy>("/expense-policies", data),
  update: (id: string, data: Partial<ExpensePolicy>) => apiClient.put<ExpensePolicy>(`/expense-policies/${id}`, data),
  remove: (id: string) => apiClient.delete(`/expense-policies/${id}`),
};

export const RecurringExpensesApi = {
  getAll: () => apiClient.get<RecurringExpense[]>("/recurring-expenses"),
  create: (data: Partial<RecurringExpense>) => apiClient.post<RecurringExpense>("/recurring-expenses", data),
  update: (id: string, data: Partial<RecurringExpense>) => apiClient.put<RecurringExpense>(`/recurring-expenses/${id}`, data),
  setActive: (id: string, isActive: boolean) => apiClient.post<RecurringExpense>(`/recurring-expenses/${id}/active`, { isActive }),
  fromCapture: (captureId: string, amountIsFixed: boolean, dayOfMonth: number | null) =>
    apiClient.post<RecurringExpense>(`/recurring-expenses/from-capture/${captureId}`, { amountIsFixed, dayOfMonth }),
  remove: (id: string) => apiClient.delete(`/recurring-expenses/${id}`),
};

export interface ActionJournalLine { account: string | null; accountId: string | null; accountName: string | null; debit: number; credit: number; description: string | null }
export interface ActionCandidate { id: string; name: string; extra: string | null }
export interface ActionInvoiceLine { description: string; quantity: number; unitPrice: number | null; accountId?: string | null }
export interface ActionProposal {
  kind: number; summary: string; question: string | null; warnings: string[];
  customerId: string | null; customerName: string | null; customerCandidates: ActionCandidate[]; lines: ActionInvoiceLine[]; paymentTerm: number; note: string | null;
  invoiceId: string | null; invoiceNumber: string | null; invoiceCandidates: ActionCandidate[]; outstandingAmount: number | null; amount: number | null; method: number;
  itemId: string | null; itemName: string | null; itemCandidates: ActionCandidate[]; oldPrice: number | null; newPrice: number | null;
  partyName: string | null; partyPhone: string | null; partyEmail: string | null; similarParties: ActionCandidate[];
  vendorId: string | null; vendorName: string | null; vendorCandidates: ActionCandidate[]; accountCandidates: ActionCandidate[];
  journalLines: ActionJournalLine[];
  partyNameEn: string | null; partyMobile: string | null; partyTaxNumber: string | null; partyCommercialRegister: string | null; partyContactPerson: string | null;
  partyAddress: string | null; partyCity: string | null; partyPaymentTermsDays: number; partyCreditLimit: number; partyBankName: string | null; partyBankAccount: string | null;
  accountId: string | null; accountName: string | null; fundingSource: number; employeeId: string | null; employeeName: string | null; employeeCandidates: ActionCandidate[];
  formKind?: string | null; fields?: ActionField[];
}
export interface ActionField { key: string; label: string; type: string; value: string | null; required: boolean; options: ActionCandidate[] }
export interface AttentionItem { key: string; label: string; count: number; amount: number | null; question: string }
export interface ChatSessionSummary { id: string; title: string; updatedAtUtc: string }

export interface AgentMessage { role: string; content: string }

export const AiAssistantApi = {
  agentChat: (messages: AgentMessage[]) => apiClient.post<{ reply: string; drafts: ActionProposal[]; toolsUsed: string[] }>("/assistant-agent/chat", { messages }),
  proposeAction: (text: string) => apiClient.post<ActionProposal>("/aiassistant/actions/propose", { text }),
  executeAction: (data: {
    kind: number; formKind?: string | null; values?: Record<string, string | null>; customerId?: string | null; lines?: ActionInvoiceLine[]; paymentTerm?: number; note?: string | null;
    invoiceId?: string | null; amount?: number | null; method?: number; itemId?: string | null; newPrice?: number | null;
    vendorId?: string | null; partyName?: string | null; partyPhone?: string | null; partyEmail?: string | null; journalLines?: ActionJournalLine[];
    accountId?: string | null; fundingSource?: number; employeeId?: string | null;
    partyNameEn?: string | null; partyMobile?: string | null; partyTaxNumber?: string | null; partyCommercialRegister?: string | null; partyContactPerson?: string | null;
    partyAddress?: string | null; partyCity?: string | null; partyPaymentTermsDays?: number; partyCreditLimit?: number; partyBankName?: string | null; partyBankAccount?: string | null;
  }) => apiClient.post<{ message: string; link: string | null }>("/assistant-agent/execute", data),
  attach: (file: File, mode: "vendor_invoice" | "receipt") => {
    const fd = new FormData(); fd.append("file", file); fd.append("mode", mode);
    return apiClient.post<ActionProposal>("/assistant-agent/attach", fd, { headers: { "Content-Type": "multipart/form-data" } });
  },
  attention: () => apiClient.get<AttentionItem[]>("/assistant-agent/attention"),
  chatSessions: () => apiClient.get<ChatSessionSummary[]>("/assistant-agent/sessions"),
  chatSession: (id: string) => apiClient.get<{ id: string; title: string; messages: AgentMessage[] }>(`/assistant-agent/sessions/${id}`),
  saveChat: (id: string | null, messages: AgentMessage[]) => apiClient.put<ChatSessionSummary>("/assistant-agent/sessions", { id, messages }),
  deleteChat: (id: string) => apiClient.delete(`/assistant-agent/sessions/${id}`),
  setPaymentMethod: (captureId: string, paymentMethod: number) => apiClient.put<ExpenseCapture>(`/aiassistant/captures/${captureId}/payment-method`, { paymentMethod }),
  setAmount: (captureId: string, amount: number) => apiClient.put<ExpenseCapture>(`/aiassistant/captures/${captureId}/amount`, { amount }),
  sendMessage: (captureId: string | null, message: string) =>
    apiClient.post<ChatTurnResponse>("/aiassistant/messages", { captureId, message }),
  getPendingReconciliation: () => apiClient.get<ExpenseCapture[]>("/aiassistant/pending-reconciliation"),
  getPendingApproval: () => apiClient.get<ExpenseCapture[]>("/aiassistant/pending-approval"),
  approve: (captureId: string) => apiClient.post<ExpenseCapture>(`/aiassistant/captures/${captureId}/approve`),
  reject: (captureId: string) => apiClient.post<ExpenseCapture>(`/aiassistant/captures/${captureId}/reject`),
  uploadProof: (captureId: string, file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiClient.post<ExpenseCapture>(`/aiassistant/captures/${captureId}/proof`, formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  startFromReceipt: (file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiClient.post<ChatTurnResponse>("/aiassistant/captures/from-receipt", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  ask: (question: string) => apiClient.post<{ answer: string }>("/aiassistant/ask", { question }),
};

export const BankReconciliationApi = {
  import: (file: File, bankAccountId: string) => {
    const formData = new FormData();
    formData.append("file", file);
    formData.append("bankAccountId", bankAccountId);
    return apiClient.post<BankStatementImportResult>("/bankreconciliation/import", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  getUnmatchedLines: () => apiClient.get<BankStatementLine[]>("/bankreconciliation/unmatched-lines"),
  autoMatch: () => apiClient.post<number>("/bankreconciliation/auto-match"),
  matchManual: (expenseCaptureId: string, bankStatementLineId: string) =>
    apiClient.post<ExpenseCapture>("/bankreconciliation/match", { expenseCaptureId, bankStatementLineId }),
};

export const BankFeedReconciliationApi = {
  getProviderStatus: () => apiClient.get<BankFeedProviderStatus>("/bank-feed-reconciliation/provider-status"),
  import: (file: File, accountId: string) => {
    const formData = new FormData();
    formData.append("file", file);
    formData.append("accountId", accountId);
    return apiClient.post<ImportBankFeedCsvResult>("/bank-feed-reconciliation/import", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  syncLive: (accountId: string, fromDate: string, toDate: string) =>
    apiClient.post<SyncLiveBankFeedResult>(`/bank-feed-reconciliation/sync-live?accountId=${accountId}&fromDate=${fromDate}&toDate=${toDate}`),
  getSummary: (accountId: string, fromDate: string, toDate: string) =>
    apiClient.get<BankFeedReconciliationSummary>(`/bank-feed-reconciliation/summary?accountId=${accountId}&fromDate=${fromDate}&toDate=${toDate}`),
  autoMatch: (accountId: string) => apiClient.post<number>(`/bank-feed-reconciliation/auto-match?accountId=${accountId}`),
  matchManual: (bankFeedTransactionId: string, journalEntryLineId: string) =>
    apiClient.post<BankFeedTransaction>("/bank-feed-reconciliation/match", { bankFeedTransactionId, journalEntryLineId }),
  unmatch: (bankFeedTransactionId: string) => apiClient.post<BankFeedTransaction>(`/bank-feed-reconciliation/${bankFeedTransactionId}/unmatch`),
};

export const DeliveryReconciliationApi = {
  import: (file: File, platformName: string) => {
    const formData = new FormData();
    formData.append("file", file);
    formData.append("platformName", platformName);
    return apiClient.post<DeliverySettlementImportResult>("/deliveryreconciliation/import", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  getImports: () => apiClient.get<DeliverySettlementImportResult[]>("/deliveryreconciliation/imports"),
  getReconciliation: (fromDate: string, toDate: string) =>
    apiClient.get<DeliveryReconciliationReport>("/deliveryreconciliation/reconciliation", { params: { fromDate, toDate } }),
};

export const DeliveryPlatformsApi = {
  getStatus: () => apiClient.get<DeliveryPlatformStatus[]>("/delivery-platforms/status"),
  getEvents: () => apiClient.get<DeliveryWebhookEvent[]>("/delivery-platforms/webhook-events"),
  retryEvent: (id: string) => apiClient.post<DeliveryWebhookEvent>(`/delivery-platforms/webhook-events/${id}/retry`),
  getItemMappings: (platformName?: string) =>
    apiClient.get<DeliveryPlatformItemMapping[]>("/delivery-platforms/item-mappings", { params: platformName ? { platformName } : {} }),
  setItemMapping: (data: SaveDeliveryPlatformItemMappingInput) => apiClient.post<DeliveryPlatformItemMapping>("/delivery-platforms/item-mappings", data),
  deleteItemMapping: (id: string) => apiClient.delete(`/delivery-platforms/item-mappings/${id}`),
  setCredential: (data: SaveDeliveryPlatformCredentialInput) => apiClient.post("/delivery-platforms/credential", data),
};

export const OpeningBalanceApi = {
  getForFiscalYear: (fiscalYearId: string) =>
    apiClient.get<JournalEntry | null>(`/openingbalance/fiscal-years/${fiscalYearId}`),
  create: (data: unknown) => apiClient.post<JournalEntry>("/openingbalance", data),
};

export const FinancialReportsApi = {
  generalLedger: (accountId: string, fromDate: string, toDate: string) =>
    apiClient.get<GeneralLedger>("/financialreports/general-ledger", { params: { accountId, fromDate, toDate } }),
  customerStatement: (customerId: string, fromDate: string, toDate: string) =>
    apiClient.get<PartnerStatement>("/financialreports/customer-statement", { params: { customerId, fromDate, toDate } }),
  vendorStatement: (vendorId: string, fromDate: string, toDate: string) =>
    apiClient.get<PartnerStatement>("/financialreports/vendor-statement", { params: { vendorId, fromDate, toDate } }),
  incomeStatement: (fromDate: string, toDate: string) =>
    apiClient.get<IncomeStatement>("/financialreports/income-statement", { params: { fromDate, toDate } }),
  balanceSheet: (asOfDate: string) =>
    apiClient.get<BalanceSheet>("/financialreports/balance-sheet", { params: { asOfDate } }),
  costCenterAnalysis: (fromDate: string, toDate: string) =>
    apiClient.get<CostCenterAnalysis>("/financialreports/cost-center-analysis", { params: { fromDate, toDate } }),
  vatSummary: (fromDate: string, toDate: string) =>
    apiClient.get<VatSummary>("/financialreports/vat-summary", { params: { fromDate, toDate } }),
  cashFlow: (fromDate: string, toDate: string) =>
    apiClient.get<CashFlowStatement>("/financialreports/cash-flow", { params: { fromDate, toDate } }),
  itemProfitability: (fromDate: string, toDate: string) =>
    apiClient.get<ItemProfitabilityReport>("/financialreports/item-profitability", { params: { fromDate, toDate } }),
  customerProfitability: (fromDate: string, toDate: string) =>
    apiClient.get<CustomerProfitabilityReport>("/financialreports/customer-profitability", { params: { fromDate, toDate } }),
  salesChannelProfitability: (fromDate: string, toDate: string) =>
    apiClient.get<SalesChannelProfitabilityReport>("/financialreports/sales-channel-profitability", { params: { fromDate, toDate } }),
  hiddenProfit: (fromDate: string, toDate: string) =>
    apiClient.get<HiddenProfitReport>("/financialreports/hidden-profit", { params: { fromDate, toDate } }),
  forecast: (asOfDate: string, historyMonths: number, forecastMonths: number) =>
    apiClient.get<ForecastReport>("/financialreports/forecast", { params: { asOfDate, historyMonths, forecastMonths } }),
  cashFlowIntelligence: (asOfDate: string) =>
    apiClient.get<CashFlowIntelligence>("/financialreports/cash-flow-intelligence", { params: { asOfDate } }),
  laborReport: (fromDate: string, toDate: string) =>
    apiClient.get<LaborReport>("/financialreports/labor-report", { params: { fromDate, toDate } }),
};

export const ManualProfitEntriesApi = {
  getAll: (dimension: ManualProfitDimension) =>
    apiClient.get<ManualProfitEntry[]>("/manualprofitentries", { params: { dimension } }),
  create: (dto: CreateManualProfitEntry) => apiClient.post<ManualProfitEntry>("/manualprofitentries", dto),
  update: (id: string, dto: UpdateManualProfitEntry) => apiClient.put<ManualProfitEntry>(`/manualprofitentries/${id}`, dto),
  remove: (id: string) => apiClient.delete(`/manualprofitentries/${id}`),
};

export const InventoryReportsApi = {
  stockValuation: () => apiClient.get<StockValuationReport>("/inventoryreports/stock-valuation"),
  movementAnalysis: (fromDate: string, toDate: string) =>
    apiClient.get<InventoryMovementReport>("/inventoryreports/movement-analysis", { params: { fromDate, toDate } }),
  reorderSuggestions: (lookbackDays = 30) =>
    apiClient.get<ReorderSuggestionReport>("/inventoryreports/reorder-suggestions", { params: { lookbackDays } }),
  purchasePriceVariance: (fromDate: string, toDate: string) =>
    apiClient.get<PurchasePriceVarianceReport>("/inventoryreports/purchase-price-variance", { params: { fromDate, toDate } }),
  recipeCost: () => apiClient.get<RecipeCostReport>("/inventoryreports/recipe-cost"),
  wasteAnalysis: (fromDate: string, toDate: string) =>
    apiClient.get<WasteAnalysisReport>("/inventoryreports/waste-analysis", { params: { fromDate, toDate } }),
};

export const PhysicalStockCountsApi = {
  getAll: () => apiClient.get<PhysicalStockCountEntry[]>("/physicalstockcounts"),
  create: (dto: CreatePhysicalStockCount) => apiClient.post<PhysicalStockCountEntry>("/physicalstockcounts", dto),
  apply: (id: string, data: { responsibility: number; employeeId?: string; note?: string }) => apiClient.post<PhysicalStockCountEntry>(`/physicalstockcounts/${id}/apply`, data),
  reject: (id: string, note?: string) => apiClient.post<PhysicalStockCountEntry>(`/physicalstockcounts/${id}/reject`, { note }),
  varianceReport: (params: { from?: string; to?: string; warehouseId?: string }) => apiClient.get<import("./types").CountVarianceRow[]>("/physicalstockcounts/variance-report", { params }),
  remove: (id: string) => apiClient.delete(`/physicalstockcounts/${id}`),
};

export const WasteEntriesApi = {
  getAll: () => apiClient.get<WasteEntryRecord[]>("/wasteentries"),
  create: (dto: CreateWasteEntry) => apiClient.post<WasteEntryRecord>("/wasteentries", dto),
};

export const FiscalPeriodsAdminApi = {
  getAllYears: () => apiClient.get<FiscalYearDetail[]>("/fiscalperiods/years"),
  closePeriod: (id: string) => apiClient.post<FiscalPeriod>(`/fiscalperiods/${id}/close`),
  reopenPeriod: (id: string) => apiClient.post<FiscalPeriod>(`/fiscalperiods/${id}/reopen`),
  closeYear: (id: string) => apiClient.post<FiscalYearDetail>(`/fiscalperiods/years/${id}/close`),
};

export const ItemCategoriesApi = {
  getAll: () => apiClient.get<ItemCategory[]>("/itemcategories"),
  create: (data: Partial<ItemCategory>) => apiClient.post<ItemCategory>("/itemcategories", data),
  remove: (id: string) => apiClient.delete(`/itemcategories/${id}`),
};

export const WarehousesApi = {
  getAll: () => apiClient.get<Warehouse[]>("/warehouses"),
  create: (data: Partial<Warehouse>) => apiClient.post<Warehouse>("/warehouses", data),
  remove: (id: string) => apiClient.delete(`/warehouses/${id}`),
};

export const ItemsApi = {
  getAll: () => apiClient.get<Item[]>("/items"),
  create: (data: Partial<Item>) => apiClient.post<Item>("/items", data),
  update: (id: string, data: Partial<Item>) => apiClient.put<Item>(`/items/${id}`, data),
  remove: (id: string) => apiClient.delete(`/items/${id}`),
  byBarcode: (code: string) => apiClient.get<Item>(`/items/by-barcode/${encodeURIComponent(code)}`),
};

export const ManufacturingApi = {
  getBoms: () => apiClient.get<ManufacturingBom[]>("/manufacturing/boms"),
  getBom: (outputItemId: string) => apiClient.get<ManufacturingBom>(`/manufacturing/boms/${outputItemId}`),
  setBom: (outputItemId: string, data: SetManufacturingBomInput) => apiClient.put<ManufacturingBom>(`/manufacturing/boms/${outputItemId}`, data),
  removeBom: (outputItemId: string) => apiClient.delete(`/manufacturing/boms/${outputItemId}`),
  getOrders: () => apiClient.get<ManufacturingOrder[]>("/manufacturing/orders"),
  createOrder: (data: CreateManufacturingOrderInput) => apiClient.post<ManufacturingOrder>("/manufacturing/orders", data),
};

export const InventoryApi = {
  getMovements: () => apiClient.get<StockMovement[]>("/inventory/movements"),
  receive: (data: unknown) => apiClient.post<StockMovement>("/inventory/receive", data),
  issue: (data: unknown) => apiClient.post<StockMovement>("/inventory/issue", data),
  getLots: () => apiClient.get<ItemLot[]>("/inventory/lots"),
  getExpiringLots: (withinDays: number) => apiClient.get<ExpiringLot[]>("/inventory/lots/expiring", { params: { withinDays } }),
};

export const SalesApi = {
  getCustomers: () => apiClient.get<Customer[]>("/sales/customers"),
  createCustomer: (data: CreateCustomerInput) => apiClient.post<Customer>("/sales/customers", data),
  updateCustomer: (id: string, data: UpdateCustomerInput) => apiClient.put<Customer>(`/sales/customers/${id}`, data),
  getInvoices: () => apiClient.get<SalesInvoice[]>("/sales/invoices"),
  getInvoice: (id: string) => apiClient.get<SalesInvoice>(`/sales/invoices/${id}`),
  createInvoice: (data: CreateSalesInvoiceInput) => apiClient.post<SalesInvoice>("/sales/invoices", data),
  recordPayment: (id: string, data: RecordSalesPaymentInput) => apiClient.post<SalesInvoice>(`/sales/invoices/${id}/payments`, data),
  getAging: () => apiClient.get<CustomerAging[]>("/sales/aging"),
  submitEInvoice: (id: string) => apiClient.post<EInvoiceStatusDto>(`/sales/invoices/${id}/submit-einvoice`),
  downloadInvoicePdf: (id: string) => apiClient.get(`/sales/invoices/${id}/pdf`, { responseType: "blob" }),
  getNotes: () => apiClient.get<SalesNote[]>("/sales/notes"),
  getNote: (id: string) => apiClient.get<SalesNote>(`/sales/notes/${id}`),
  createNote: (data: CreateSalesNoteInput) => apiClient.post<SalesNote>("/sales/notes", data),
  downloadNotePdf: (id: string) => apiClient.get(`/sales/notes/${id}/pdf`, { responseType: "blob" }),
  submitNoteEInvoice: (id: string) => apiClient.post<EInvoiceNoteStatusDto>(`/sales/notes/${id}/submit-einvoice`),
};

export const EInvoicingApi = {
  getSettings: () => apiClient.get<EInvoicingSettings>("/einvoicing/settings"),
  updateSettings: (data: UpdateEInvoicingSettingsInput) => apiClient.put<EInvoicingSettings>("/einvoicing/settings", data),
};

export const ZatcaOnboardingApi = {
  getStatus: () => apiClient.get<ZatcaOnboardingStatus>("/einvoicing/zatca/onboarding"),
  generateCsr: (data: SaveZatcaOnboardingDetailsInput) => apiClient.post<ZatcaOnboardingStatus>("/einvoicing/zatca/onboarding/csr", data),
  requestComplianceCsid: (otp: string) => apiClient.post<ZatcaOnboardingStatus>("/einvoicing/zatca/onboarding/compliance-csid", { otp }),
  runComplianceChecks: () => apiClient.post<ZatcaOnboardingStatus>("/einvoicing/zatca/onboarding/compliance-checks"),
  requestProductionCsid: () => apiClient.post<ZatcaOnboardingStatus>("/einvoicing/zatca/onboarding/production-csid"),
};

export const PurchasingApi = {
  getVendors: () => apiClient.get<Vendor[]>("/purchasing/vendors"),
  createVendor: (data: CreateVendorInput) => apiClient.post<Vendor>("/purchasing/vendors", data),
  updateVendor: (id: string, data: UpdateVendorInput) => apiClient.put<Vendor>(`/purchasing/vendors/${id}`, data),
  getInvoices: () => apiClient.get<PurchaseInvoice[]>("/purchasing/invoices"),
  getInvoice: (id: string) => apiClient.get<PurchaseInvoice>(`/purchasing/invoices/${id}`),
  scanInvoice: (file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiClient.post<InvoiceScanResult>("/purchasing/invoices/scan", formData, {
      headers: { "Content-Type": "multipart/form-data" },
    });
  },
  createInvoice: (data: CreatePurchaseInvoiceInput) => apiClient.post<PurchaseInvoice>("/purchasing/invoices", data),
  getPendingInvoices: () => apiClient.get<import("./types").PendingPurchaseInvoice[]>("/purchasing/invoices/pending"),
  approvePendingInvoice: (id: string) => apiClient.post<PurchaseInvoice>(`/purchasing/invoices/pending/${id}/approve`),
  rejectPendingInvoice: (id: string, reason: string) => apiClient.post(`/purchasing/invoices/pending/${id}/reject`, { reason }),
  recordPayment: (id: string, data: RecordPurchasePaymentInput) => apiClient.post<PurchaseInvoice>(`/purchasing/invoices/${id}/payments`, data),
  getAging: () => apiClient.get<VendorAging[]>("/purchasing/aging"),
  downloadInvoicePdf: (id: string) => apiClient.get(`/purchasing/invoices/${id}/pdf`, { responseType: "blob" }),
  receiveInventoryPurchase: (data: ReceiveInventoryPurchaseInput) =>
    apiClient.post<InventoryReceipt>("/purchasing/invoices/receive-inventory", data),
};

export interface QrOrderingSettings { enabled: boolean; warehouseId: string | null; latitude: number | null; longitude: number | null; radiusMeters: number; hasLocation: boolean }
export interface QrTableCode { tableId: string; number: string; sectionName: string | null; code: string }
export interface QrOrderRequest { id: string; tableNumber: string; status: number; distanceMeters: number; note: string | null; createdAtUtc: string; lines: { itemName: string; quantity: number; unitPrice: number; notes: string | null }[] }

export const QrOrdersApi = {
  pending: () => apiClient.get<QrOrderRequest[]>("/qr-orders/pending"),
  approve: (id: string) => apiClient.post<{ orderId: string }>(`/qr-orders/${id}/approve`),
  reject: (id: string) => apiClient.post(`/qr-orders/${id}/reject`),
  getSettings: () => apiClient.get<QrOrderingSettings>("/qr-orders/settings"),
  saveSettings: (data: QrOrderingSettings) => apiClient.put<QrOrderingSettings>("/qr-orders/settings", data),
  setLocation: (latitude: number, longitude: number) => apiClient.put<QrOrderingSettings>("/qr-orders/location", { latitude, longitude }),
  codes: () => apiClient.get<QrTableCode[]>("/qr-orders/codes"),
  rotate: () => apiClient.post<QrTableCode[]>("/qr-orders/rotate-codes"),
};

export const RestaurantApi = {
  getTables: () => apiClient.get<RestaurantTable[]>("/restaurant/tables"),
  createTable: (data: CreateRestaurantTableInput) => apiClient.post<RestaurantTable>("/restaurant/tables", data),
  setTableStatus: (id: string, status: RestaurantTableStatus) =>
    apiClient.put<RestaurantTable>(`/restaurant/tables/${id}/status`, { status }),

  getMenu: () => apiClient.get<MenuItem[]>("/restaurant/menu"),
  importMenu: (rows: MenuImportRow[], apply: boolean, updateExistingPrices: boolean) =>
    apiClient.post<MenuImportResult>("/restaurant/menu/import", { rows, apply, updateExistingPrices }),
  scanMenu: (file: File) => {
    const form = new FormData();
    form.append("file", file);
    return apiClient.post<MenuScanResult>("/restaurant/menu/scan", form, { headers: { "Content-Type": "multipart/form-data" } });
  },
  createOpenPriceItem: (name: string) => apiClient.post("/restaurant/menu/open-price-item", { name }),
  readMenuExcel: (file: File) => {
    const form = new FormData();
    form.append("file", file);
    return apiClient.post<MenuScanResult>("/restaurant/menu/excel", form, { headers: { "Content-Type": "multipart/form-data" } });
  },
  getRecipe: (itemId: string) => apiClient.get<RecipeLine[]>(`/restaurant/menu/${itemId}/recipe`),
  setMenuItem: (itemId: string, data: SetMenuItemInput) => apiClient.put(`/restaurant/menu/${itemId}`, data),

  getOrders: (includeClosed = false) => apiClient.get<RestaurantOrder[]>("/restaurant/orders", { params: { includeClosed } }),
  getOrder: (id: string) => apiClient.get<RestaurantOrder>(`/restaurant/orders/${id}`),
  createOrder: (data: CreateRestaurantOrderInput) => apiClient.post<RestaurantOrder>("/restaurant/orders", data),
  addLine: (orderId: string, data: AddOrderLineInput) => apiClient.post<RestaurantOrder>(`/restaurant/orders/${orderId}/lines`, data),
  updateLineQuantity: (orderId: string, lineId: string, quantity: number) =>
    apiClient.put<RestaurantOrder>(`/restaurant/orders/${orderId}/lines/${lineId}`, { quantity }),
  removeLine: (orderId: string, lineId: string) => apiClient.delete<RestaurantOrder>(`/restaurant/orders/${orderId}/lines/${lineId}`),
  setLineDiscount: (orderId: string, lineId: string, data: SetLineDiscountInput) =>
    apiClient.put<RestaurantOrder>(`/restaurant/orders/${orderId}/lines/${lineId}/discount`, data),
  setOrderDiscount: (orderId: string, data: SetOrderDiscountInput) =>
    apiClient.put<RestaurantOrder>(`/restaurant/orders/${orderId}/discount`, data),
  setLineKitchenStatus: (orderId: string, lineId: string, data: SetLineKitchenStatusInput) =>
    apiClient.put<RestaurantOrder>(`/restaurant/orders/${orderId}/lines/${lineId}/kitchen-status`, data),
  splitOrder: (orderId: string, data: SplitOrderInput) =>
    apiClient.post<SplitOrderResult>(`/restaurant/orders/${orderId}/split`, data),
  moveOrderTable: (orderId: string, data: MoveOrderTableInput) =>
    apiClient.post<RestaurantOrder>(`/restaurant/orders/${orderId}/move-table`, data),
  mergeOrders: (targetOrderId: string, data: MergeOrdersInput) =>
    apiClient.post<RestaurantOrder>(`/restaurant/orders/${targetOrderId}/merge`, data),
  syncOfflineOrders: (data: { orders: OfflineOrderInput[] }) =>
    apiClient.post<OfflineOrderResult[]>("/restaurant/orders/offline-sync", data),
  setOrderLoyalty: (orderId: string, data: SetOrderLoyaltyInput) =>
    apiClient.put<RestaurantOrder>(`/restaurant/orders/${orderId}/loyalty`, data),
  clearOrderLoyalty: (orderId: string) => apiClient.delete<RestaurantOrder>(`/restaurant/orders/${orderId}/loyalty`),
  cancelOrder: (orderId: string) => apiClient.post<RestaurantOrder>(`/restaurant/orders/${orderId}/cancel`),
  billOrder: (orderId: string, data: BillOrderInput) => apiClient.post<RestaurantOrder>(`/restaurant/orders/${orderId}/bill`, data),
  voidOrder: (orderId: string, data: VoidOrderInput) => apiClient.post<RestaurantOrder>(`/restaurant/orders/${orderId}/void`, data),
};

export const LoyaltyApi = {
  getSettings: () => apiClient.get<LoyaltySettings>("/restaurant/loyalty/settings"),
  updateSettings: (data: LoyaltySettings) => apiClient.put<LoyaltySettings>("/restaurant/loyalty/settings", data),
  getMembers: (search?: string) => apiClient.get<LoyaltyMember[]>("/restaurant/loyalty/members", { params: { search } }),
  findByPhone: (phone: string) => apiClient.get<LoyaltyMember>("/restaurant/loyalty/members/by-phone", { params: { phone } }),
  getMember: (id: string) => apiClient.get<LoyaltyMemberDetail>(`/restaurant/loyalty/members/${id}`),
  createMember: (data: { name: string; phone: string; notes?: string | null }) => apiClient.post<LoyaltyMember>("/restaurant/loyalty/members", data),
  updateMember: (id: string, data: { name: string; phone: string; notes?: string | null }) =>
    apiClient.put<LoyaltyMember>(`/restaurant/loyalty/members/${id}`, data),
  adjustPoints: (id: string, data: { points: number; note?: string | null }) =>
    apiClient.post<LoyaltyMember>(`/restaurant/loyalty/members/${id}/adjust`, data),
};

export const CashierShiftsApi = {
  getActive: (employeeId: string) => apiClient.get<CashierShift | null>("/cashiershifts/active", { params: { employeeId } }),
  open: (data: OpenCashierShiftInput) => apiClient.post<CashierShift>("/cashiershifts/open", data),
  close: (shiftId: string, data: CloseCashierShiftInput) => apiClient.post<CashierShift>(`/cashiershifts/${shiftId}/close`, data),
};

export const UsersApi = {
  getAll: () => apiClient.get<AppUser[]>("/users"),
  setBranch: (id: string, warehouseId: string | null) => apiClient.put<AppUser>(`/users/${id}/branch`, { warehouseId }),
  create: (data: CreateUserInput) => apiClient.post<AppUser>("/users", data),
  updateRoles: (id: string, roles: string[]) => apiClient.put<AppUser>(`/users/${id}/roles`, { roles }),
  updateModules: (id: string, modules: string[]) => apiClient.put<AppUser>(`/users/${id}/modules`, { modules }),
  deactivate: (id: string) => apiClient.post<AppUser>(`/users/${id}/deactivate`),
  activate: (id: string) => apiClient.post<AppUser>(`/users/${id}/activate`),
  linkEmployee: (id: string, employeeId: string | null) => apiClient.put<AppUser>(`/users/${id}/employee-link`, { employeeId }),
  createPosCashier: (data: { fullName: string; pin: string }) => apiClient.post<AppUser>("/users/pos-cashier", data),
  setPosPin: (id: string, pin: string | null) => apiClient.put<AppUser>(`/users/${id}/pos-pin`, { pin }),
  rename: (id: string, fullName: string) => apiClient.put(`/users/${id}/name`, { fullName }),
  resetPassword: (id: string, newPassword: string) => apiClient.put(`/users/${id}/password`, { newPassword }),
  remove: (id: string) => apiClient.delete(`/users/${id}`),
};

export const AlertsApi = {
  getAll: () => apiClient.get<AlertsReport>("/alerts"),
};

export const WhatsAppApi = {
  getStatus: () => apiClient.get<WhatsAppStatus>("/whatsapp/status"),
  saveCredential: (data: SaveWhatsAppCredentialInput) => apiClient.post<WhatsAppStatus>("/whatsapp/credential", data),
  sendTest: () => apiClient.post<WhatsAppSendResult>("/whatsapp/test"),
  sendAlertsNow: () => apiClient.post<WhatsAppSendResult>("/whatsapp/send-alerts"),
};

export const UsageApi = {
  get: () => apiClient.get<Usage>("/usage"),
};

/// Not tenant-scoped and unauthenticated — public self-service trial signup.
export const TrialApi = {
  signUp: (data: TrialSignupRequest) => systemApiClient.post<TrialSignupResponse>("/trial/signup", data),
};

export const AuditLogApi = {
  getAll: (params: { entityName?: string; fromUtc?: string; toUtc?: string; take?: number }) =>
    apiClient.get<AuditLogEntry[]>("/audit-log", { params }),
  getEntityNames: () => apiClient.get<string[]>("/audit-log/entity-names"),
};

export const LoginHistoryApi = {
  getAll: (params: { userId?: string; fromUtc?: string; toUtc?: string; take?: number }) =>
    apiClient.get<LoginHistoryEntry[]>("/login-history", { params }),
};

function downloadBlob(data: Blob, fileName: string) {
  const url = URL.createObjectURL(data);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

export const SupportApi = {
  getMyTickets: () => apiClient.get<SupportTicketSummary[]>("/support/tickets"),
  getTicket: (id: string) => apiClient.get<SupportTicket>(`/support/tickets/${id}`),
  createTicket: (subject: string, body: string, files: File[], helpContext?: string) => {
    const form = new FormData();
    form.append("Subject", subject);
    form.append("Body", body);
    if (helpContext) form.append("HelpContext", helpContext);
    files.forEach((f) => form.append("attachments", f));
    return apiClient.post<SupportTicket>("/support/tickets", form);
  },
  addMessage: (id: string, body: string, files: File[]) => {
    const form = new FormData();
    form.append("Body", body);
    files.forEach((f) => form.append("attachments", f));
    return apiClient.post<SupportTicket>(`/support/tickets/${id}/messages`, form);
  },
  downloadAttachment: async (ticketId: string, attachmentId: string, fileName: string) => {
    const res = await apiClient.get(`/support/tickets/${ticketId}/attachments/${attachmentId}`, { responseType: "blob" });
    downloadBlob(res.data, fileName);
  },
};

/// Not tenant-scoped — the one unified support inbox across every tenant, authenticated by system key.
export const SystemSupportApi = {
  getAllTickets: (systemKey: string, status?: string) =>
    systemApiClient.get<SupportTicketSummary[]>("/system/support/tickets", {
      params: status ? { status } : undefined,
      headers: { "X-System-Key": systemKey.trim() },
    }),
  getTicket: (systemKey: string, id: string) =>
    systemApiClient.get<SupportTicket>(`/system/support/tickets/${id}`, { headers: { "X-System-Key": systemKey.trim() } }),
  reply: (systemKey: string, id: string, body: string) =>
    systemApiClient.post<SupportTicket>(`/system/support/tickets/${id}/messages`, { body }, { headers: { "X-System-Key": systemKey.trim() } }),
  updateStatus: (systemKey: string, id: string, status: SupportTicketStatus) =>
    systemApiClient.patch(`/system/support/tickets/${id}/status`, JSON.stringify(status), {
      headers: { "X-System-Key": systemKey, "Content-Type": "application/json" },
    }),
  downloadAttachment: async (systemKey: string, attachmentId: string, fileName: string) => {
    const res = await systemApiClient.get(`/system/support/attachments/${attachmentId}`, {
      responseType: "blob",
      headers: { "X-System-Key": systemKey.trim() },
    });
    downloadBlob(res.data, fileName);
  },
};

/// Not tenant-scoped — authenticated by a system key passed per call, never stored.
export const SystemApi = {
  createTenant: (systemKey: string, data: ProvisionTenantRequest) =>
    systemApiClient.post<Tenant>("/system/tenants", data, { headers: { "X-System-Key": systemKey.trim() } }),
  getTenants: (systemKey: string, demoOnly: boolean) =>
    systemApiClient.get<Tenant[]>("/system/tenants", { params: { demoOnly }, headers: { "X-System-Key": systemKey.trim() } }),
  expireDemoTenants: (systemKey: string) =>
    systemApiClient.post<{ deactivatedCount: number }>("/system/tenants/expire-demo", null, { headers: { "X-System-Key": systemKey.trim() } }),
  transferUser: (systemKey: string, data: TransferUserRequest) =>
    systemApiClient.post<TransferUserResult>("/system/users/transfer", data, { headers: { "X-System-Key": systemKey.trim() } }),
  resetUserPassword: (systemKey: string, data: ResetSystemUserPasswordRequest) =>
    systemApiClient.post("/system/users/reset-password", data, { headers: { "X-System-Key": systemKey.trim() } }),
  deleteTenantData: (systemKey: string, tenantId: string, data: DataDeletionRequest) =>
    systemApiClient.post<DataDeletionRecord>(`/system/tenants/${tenantId}/delete-data`, data, { headers: { "X-System-Key": systemKey.trim() } }),
  getDataDeletionRecords: (systemKey: string) =>
    systemApiClient.get<DataDeletionRecord[]>("/system/data-deletion-records", { headers: { "X-System-Key": systemKey.trim() } }),
};

/// Not tenant-scoped — reads are authenticated by a system key passed per call, never stored.
export const MarketingApi = {
  getPageViews: (systemKey: string) =>
    systemApiClient.get<MarketingPageView[]>("/marketing/pageviews", { headers: { "X-System-Key": systemKey.trim() } }),
  getStats: (systemKey: string) =>
    systemApiClient.get<MarketingPageViewStats>("/marketing/pageviews/stats", { headers: { "X-System-Key": systemKey.trim() } }),
};

/// Customer-facing (JWT-authenticated, Admin role) view of the tenant's own subscription/invoices.
export interface ExtrasInfo {
  enabled: boolean;
  isHr: boolean;
  planCode: string;
  planName: string;
  includedBranches: number;
  paidBranches: number;
  usedBranches: number;
  includedUsers: number;
  paidUsers: number;
  usedUsers: number;
  branchPrice: number;
  userPrice: number;
  branchAvailable: boolean;
  userAvailable: boolean;
  upgradePlans: string[];
}

export interface UpgradeOfferPlan { planCode: string; includedBranches: number; includedUsers: number; price: number; listPrice: number | null; launchOffer: boolean }
export interface StandalonePlan { planCode: string; price: number; currency: string; includedEmployees: number | null; includedUsers: number; includedBranches: number | null }
export interface UpgradeOffer { show: boolean; currency: string; plans: UpgradeOfferPlan[]; reachedLimits?: { kind: "employees" | "users" | "branches"; used: number; limit: number }[]; standalone?: StandalonePlan | null }

export interface FreeExpiry { endsAtUtc: string; readOnlyUntilUtc: string; daysLeft: number; phase: "None" | "Free" | "ReadOnly" | "Locked" }

export interface CompanyProfile { companyNameAr: string; companyNameEn: string; taxRegistrationNumber: string | null; commercialRegisterNumber: string | null; address: string | null; city: string | null; phone: string | null }
export const CompanyProfileApi = {
  get: () => apiClient.get<CompanyProfile>("/company-profile"),
  update: (data: CompanyProfile) => apiClient.put<CompanyProfile>("/company-profile", data),
};

export const MySubscriptionApi = {
  getFreeExpiry: () => apiClient.get<FreeExpiry | null>("/my-subscription/free-expiry"),
  getUpgradeOffer: () => apiClient.get<UpgradeOffer>("/my-subscription/upgrade-offer"),
  get: () => apiClient.get<TenantSubscription>("/my-subscription"),
  getInvoices: () => apiClient.get<SubscriptionInvoice[]>("/my-subscription/invoices"),
  getBankTransferInfo: () => apiClient.get<BankTransferInfo>("/my-subscription/bank-transfer"),
  getCardPaymentOptions: () =>
    apiClient.get<{ enabled: boolean; plans: { planCode: string; monthly: boolean; annual: boolean }[] }>("/my-subscription/card-payments"),
  getExtras: () => apiClient.get<ExtrasInfo>("/my-subscription/extras"),
  getAiCredits: () => apiClient.get<{ balance: number }>("/my-subscription/ai-credits"),
  getFreePlan: () => apiClient.get<import("./types").FreePlanUsage | null>("/my-subscription/free-plan"),
  changeExtras: (kind: "branch" | "user", delta: number) =>
    apiClient.post<{ checkoutUrl: string | null; newQuantity: number }>("/my-subscription/extras", { kind, delta }),
  upgradePlan: (planCode: string) => apiClient.post("/my-subscription/upgrade", { planCode }),
  startCheckout: (planCode: string, annual: boolean) => apiClient.post<{ url: string }>("/my-subscription/checkout", { planCode, annual }),
  downloadInvoicePdf: (invoiceId: string, lang: string) =>
    apiClient.get<Blob>(`/my-subscription/invoices/${invoiceId}/pdf`, { params: { lang }, responseType: "blob" }),
  reportPayment: (invoiceId: string, paymentReference: string | null, note: string | null) =>
    apiClient.post<{ ticketId: string; ticketNumber: number }>(
      `/my-subscription/invoices/${invoiceId}/report-payment`,
      { paymentReference, note }
    ),
};

export interface RenewalDue {
  tenantId: string;
  companyCode: string;
  companyNameAr: string;
  companyNameEn: string;
  planNameAr: string;
  status: number;
  currentPeriodEnd: string;
  daysLeft: number;
  paymentProvider: string;
  contactName: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
}

export const SubscriptionsApi = {
  getPlans: (systemKey: string) =>
    systemApiClient.get<SubscriptionPlan[]>("/system/subscriptions/plans", { headers: { "X-System-Key": systemKey.trim() } }),
  /** One page of companies; the total count comes back in the X-Total-Count header. */
  getTenantSubscriptions: (systemKey: string, search = "", page = 1, pageSize = 25) =>
    systemApiClient.get<TenantSubscription[]>("/system/subscriptions/tenants", {
      params: { search: search || undefined, page, pageSize },
      headers: { "X-System-Key": systemKey.trim() },
    }),
  /** Companies whose paid period or trial ends within `days` days (or already ended), soonest first. */
  getRenewalsDue: (systemKey: string, days = 7) =>
    systemApiClient.get<RenewalDue[]>("/system/subscriptions/renewals", { params: { days }, headers: { "X-System-Key": systemKey.trim() } }),
  getTenantActivity: (systemKey: string, tenantId: string) =>
    systemApiClient.get<TenantActivity[]>(`/system/subscriptions/tenants/${tenantId}/activity`, { headers: { "X-System-Key": systemKey.trim() } }),
  changeProductScope: (systemKey: string, tenantId: string, productScope: number) =>
    systemApiClient.put(`/system/tenants/${tenantId}/product-scope`, { productScope }, { headers: { "X-System-Key": systemKey.trim() } }),
  changeCompanyCode: (systemKey: string, tenantId: string, newCompanyCode: string) =>
    systemApiClient.put(`/system/tenants/${tenantId}/company-code`, { newCompanyCode }, { headers: { "X-System-Key": systemKey.trim() } }),
  capacity: (systemKey: string) =>
    systemApiClient.get<{ totalCompanies: number; activeCompanies: number; comfortableUpTo: number; raiseServerAt: number; hardCeiling: number }>("/system/subscriptions/capacity", { headers: { "X-System-Key": systemKey.trim() } }),
  deleteForever: (systemKey: string, tenantId: string, confirmCompanyCode: string) =>
    systemApiClient.post(`/system/tenants/${tenantId}/delete-forever`, { confirmCompanyCode }, { headers: { "X-System-Key": systemKey.trim() } }),
  setPlan: (systemKey: string, tenantId: string, planId: string) =>
    systemApiClient.put<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/plan`, { planId }, { headers: { "X-System-Key": systemKey.trim() } }),
  setBillingAccount: (systemKey: string, tenantId: string, billingAccountId: string | null) =>
    systemApiClient.put<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/billing-account`, { billingAccountId }, { headers: { "X-System-Key": systemKey.trim() } }),
  suspend: (systemKey: string, tenantId: string) =>
    systemApiClient.post<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/suspend`, null, { headers: { "X-System-Key": systemKey.trim() } }),
  activatePaid: (systemKey: string, tenantId: string, planId: string, paymentReference: string | null, annual = false) =>
    systemApiClient.post<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/activate-paid`, { planId, paymentReference, annual }, { headers: { "X-System-Key": systemKey.trim() } }),
  startWithFreeMonths: (systemKey: string, tenantId: string, planId: string, months: number) =>
    systemApiClient.post<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/free-months`, { planId, months }, { headers: { "X-System-Key": systemKey.trim() } }),
  setDiscount: (systemKey: string, tenantId: string, percent: number, months: number) =>
    systemApiClient.put<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/discount`, { percent, months }, { headers: { "X-System-Key": systemKey.trim() } }),
  setBillingPeriod: (systemKey: string, tenantId: string, annual: boolean) =>
    systemApiClient.put<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/billing-period`, { annual }, { headers: { "X-System-Key": systemKey.trim() } }),
  reactivate: (systemKey: string, tenantId: string) =>
    systemApiClient.post<TenantSubscription>(`/system/subscriptions/tenants/${tenantId}/reactivate`, null, { headers: { "X-System-Key": systemKey.trim() } }),
  getInvoices: (systemKey: string, tenantId?: string) =>
    systemApiClient.get<SubscriptionInvoice[]>("/system/subscriptions/invoices", { params: tenantId ? { tenantId } : undefined, headers: { "X-System-Key": systemKey.trim() } }),
  markInvoicePaid: (systemKey: string, invoiceId: string, paymentReference: string | null) =>
    systemApiClient.post<SubscriptionInvoice>(`/system/subscriptions/invoices/${invoiceId}/mark-paid`, { paymentReference }, { headers: { "X-System-Key": systemKey.trim() } }),
  runBillingCycle: (systemKey: string) =>
    systemApiClient.post<BillingRunResult>("/system/subscriptions/run-billing-cycle", null, { headers: { "X-System-Key": systemKey.trim() } }),
};

export const ReservationsApi = {
  getAll: (date?: string, status?: ReservationStatus) => apiClient.get<Reservation[]>("/restaurant/reservations", { params: { date, status } }),
  create: (data: SaveReservationInput) => apiClient.post<Reservation>("/restaurant/reservations", data),
  update: (id: string, data: SaveReservationInput) => apiClient.put<Reservation>(`/restaurant/reservations/${id}`, data),
  cancel: (id: string) => apiClient.post<Reservation>(`/restaurant/reservations/${id}/cancel`),
  noShow: (id: string) => apiClient.post<Reservation>(`/restaurant/reservations/${id}/no-show`),
  seat: (id: string, data: SeatReservationInput) => apiClient.post<SeatReservationResult>(`/restaurant/reservations/${id}/seat`, data),
};

export const AiUsageApi = {
  getOverview: (systemKey: string) =>
    systemApiClient.get<AiUsageOverview>("/system/ai-usage", { headers: { "X-System-Key": systemKey.trim() } }),
};

export const MarketersApi = {
  list: (key: string) => systemApiClient.get<import("./types").MarketerSummary[]>("/system/marketers", { headers: { "X-System-Key": key } }),
  create: (key: string, body: { name: string; code?: string; email?: string; notes?: string }) =>
    systemApiClient.post("/system/marketers", body, { headers: { "X-System-Key": key } }),
  setActive: (key: string, id: string, active: boolean) =>
    systemApiClient.post(`/system/marketers/${id}/active`, { active }, { headers: { "X-System-Key": key } }),
  commissions: (key: string, id: string) =>
    systemApiClient.get<import("./types").MarketerCommission[]>(`/system/marketers/${id}/commissions`, { headers: { "X-System-Key": key } }),
  payOut: (key: string, id: string, note?: string) =>
    systemApiClient.post<import("./types").MarketerCurrencyTotals[]>(`/system/marketers/${id}/pay-out`, { note }, { headers: { "X-System-Key": key } }),
  voidCommission: (key: string, commissionId: string, reason?: string) =>
    systemApiClient.post(`/system/marketers/commissions/${commissionId}/void`, { reason }, { headers: { "X-System-Key": key } }),
};

export const IntegrationApi = {
  getKeys: () => apiClient.get<import("./types").IntegrationApiKey[]>("/integration-admin/keys"),
  createKey: (name: string) => apiClient.post<import("./types").CreatedIntegrationApiKey>("/integration-admin/keys", { name }),
  revokeKey: (id: string) => apiClient.delete(`/integration-admin/keys/${id}`),
  getInbox: (status?: string) => apiClient.get<import("./types").IntegrationInboxItem[]>("/integration-admin/inbox", { params: status ? { status } : {} }),
  getItem: (id: string) => apiClient.get<import("./types").IntegrationInboxItem>(`/integration-admin/inbox/${id}`),
  approve: (id: string) => apiClient.post<import("./types").IntegrationInboxItem>(`/integration-admin/inbox/${id}/approve`),
  reject: (id: string, reason?: string) => apiClient.post<import("./types").IntegrationInboxItem>(`/integration-admin/inbox/${id}/reject`, { reason }),
  approveAll: () => apiClient.post<{ approved: number; failed: number }>("/integration-admin/inbox/approve-all"),
  importItems: (items: unknown[]) =>
    apiClient.post<{ accepted: number; duplicates: number; rejected: number; results: { externalRef: string; type: string; error: string | null }[] }>("/integration-admin/inbox/import", { items }),
};

export const StockTransfersApi = {
  getAll: (status?: string) => apiClient.get<import("./types").StockTransfer[]>("/inventory/transfers", { params: status ? { status } : {} }),
  send: (data: { fromWarehouseId: string; toWarehouseId: string; transferDate: string; notes?: string; lines: { itemId: string; quantity: number; lotNumber?: string }[] }) =>
    apiClient.post<import("./types").StockTransfer>("/inventory/transfers", data),
  receive: (id: string, note: string | undefined, lines?: { itemId: string; lotNumber?: string | null; receivedQuantity: number }[]) =>
    apiClient.post<import("./types").StockTransfer>(`/inventory/transfers/${id}/receive`, { note, lines }),
  cancel: (id: string) => apiClient.post<import("./types").StockTransfer>(`/inventory/transfers/${id}/cancel`),
  getBranchStockSetting: () => apiClient.get<{ enforced: boolean }>("/inventory/branch-stock-setting"),
  setBranchStockSetting: (enforced: boolean) => apiClient.put<{ enforced: boolean }>("/inventory/branch-stock-setting", { enforced }),
  warehouseStock: (warehouseId?: string) => apiClient.get<import("./types").WarehouseStockRow[]>("/inventory/warehouse-stock", { params: warehouseId ? { warehouseId } : {} }),
  branchMinimums: () => apiClient.get<unknown[]>("/inventory/branch-minimums"),
  shortageAlerts: () => apiClient.get<unknown[]>("/inventory/branch-minimums/alerts"),
  setBranchMinimum: (data: { warehouseId: string; itemId: string; minimumQuantity: number }) => apiClient.put("/inventory/branch-minimums", data),
  adjustments: () => apiClient.get<unknown[]>("/inventory/adjustments"),
  createAdjustment: (data: { warehouseId: string; itemId: string; isIncrease: boolean; quantity: number; unitCost?: number; reason: number; adjustmentDate: string; notes?: string; lotNumber?: string; expiryDate?: string }) =>
    apiClient.post("/inventory/adjustments", data),
};

export const EmployeeDebtsApi = {
  getAll: (employeeId?: string) => apiClient.get<unknown[]>("/employee-debts", { params: employeeId ? { employeeId } : {} }),
  createAdvance: (data: { employeeId: string; kind: number; amount: number; debtDate: string; description?: string; monthlyInstallment?: number; paidFrom?: string }) => apiClient.post("/employee-debts/advance", data),
  update: (id: string, data: { monthlyInstallment?: number; cancel?: boolean }) => apiClient.put(`/employee-debts/${id}`, data),
  proposals: (runId: string) => apiClient.get<unknown[]>(`/employee-debts/payroll/${runId}`),
  approve: (runId: string, items: { debtId: string; amount: number }[]) => apiClient.post(`/employee-debts/payroll/${runId}/approve`, { items }),
};

export interface TradeLineInput { description: string; quantity: number; unitPrice: number; vatRate: number | null; accountId?: string | null }
export interface TradeLine { lineNumber: number; description: string; quantity: number; unitPrice: number; lineTotal: number; vatRate: number; vatAmount: number; accountId?: string | null }
export interface Quotation {
  id: string; quotationNumber: string; quotationDate: string; validUntil: string | null; isExpired: boolean; customerId: string; customerName: string;
  status: number; notes: string | null; terms: string | null; subTotal: number; vatAmount: number; totalAmount: number; convertedInvoiceId: string | null; lines: TradeLine[];
}
export interface PurchaseOrder {
  id: string; orderNumber: string; orderDate: string; expectedDate: string | null; vendorId: string; vendorName: string; status: number; notes: string | null;
  subTotal: number; vatAmount: number; totalAmount: number; approvedBy: string | null; convertedInvoiceId: string | null; lines: TradeLine[];
}
export const QuotationsApi = {
  getAll: () => apiClient.get<Quotation[]>("/sales/quotations"),
  create: (d: { customerId: string; quotationDate: string; validUntil: string | null; notes: string | null; terms: string | null; lines: TradeLineInput[] }) => apiClient.post<Quotation>("/sales/quotations", d),
  update: (id: string, d: { customerId: string; quotationDate: string; validUntil: string | null; notes: string | null; terms: string | null; lines: TradeLineInput[] }) => apiClient.put<Quotation>(`/sales/quotations/${id}`, d),
  setStatus: (id: string, status: number) => apiClient.post<Quotation>(`/sales/quotations/${id}/status`, { status }),
  downloadPdf: (id: string) => apiClient.get(`/sales/quotations/${id}/pdf`, { responseType: "blob" }),
  convert: (id: string, d: { invoiceDate: string; fiscalPeriodId: string; paymentTerm: number; warehouseId?: string | null }) => apiClient.post<Quotation>(`/sales/quotations/${id}/convert`, d),
};
export const PurchaseOrdersApi = {
  getAll: () => apiClient.get<PurchaseOrder[]>("/purchasing/orders"),
  create: (d: { vendorId: string; orderDate: string; expectedDate: string | null; notes: string | null; lines: TradeLineInput[] }) => apiClient.post<PurchaseOrder>("/purchasing/orders", d),
  update: (id: string, d: { vendorId: string; orderDate: string; expectedDate: string | null; notes: string | null; lines: TradeLineInput[] }) => apiClient.put<PurchaseOrder>(`/purchasing/orders/${id}`, d),
  approve: (id: string) => apiClient.post<PurchaseOrder>(`/purchasing/orders/${id}/approve`),
  cancel: (id: string) => apiClient.post<PurchaseOrder>(`/purchasing/orders/${id}/cancel`),
  convert: (id: string, d: { invoiceDate: string; fiscalPeriodId: string; paymentTerm: number; defaultAccountId?: string | null }) => apiClient.post<PurchaseOrder>(`/purchasing/orders/${id}/convert`, d),
};

export interface PurchaseNote {
  id: string; noteNumber: string; noteType: number; noteDate: string; originalInvoiceId: string; originalInvoiceNumber: string; vendorId: string; vendorName: string;
  reason: string; notes: string | null; subTotal: number; vatAmount: number; totalAmount: number; journalEntryId: string | null;
  lines: { lineNumber: number; description: string; quantity: number; unitPrice: number; lineTotal: number; vatRate: number; vatAmount: number; accountId: string }[];
}
export const PurchaseNotesApi = {
  getAll: () => apiClient.get<PurchaseNote[]>("/purchasing/notes"),
  create: (d: { originalInvoiceId: string; noteType: number; noteDate: string; fiscalPeriodId: string; reason: string; notes: string | null; lines: { description: string; quantity: number; unitPrice: number; vatRate: number | null; accountId: string }[] }) => apiClient.post<PurchaseNote>("/purchasing/notes", d),
};

export interface RecurringLine { description: string; quantity: number; unitPrice: number; vatRate: number | null }
export interface RecurringInvoice {
  id: string; title: string; customerId: string; customerName: string; intervalMonths: number; dayOfMonth: number; startDate: string; endDate: string | null;
  paymentTerm: number; notes: string | null; isActive: boolean; total: number; pendingCount: number; lines: RecurringLine[];
}
export interface RecurringDue { id: string; recurringInvoiceId: string; title: string; customerName: string; dueDate: string; periodKey: string; status: number; paymentTerm: number; total: number; invoiceId: string | null; lines: RecurringLine[] }
export const RecurringInvoicesApi = {
  getAll: () => apiClient.get<RecurringInvoice[]>("/sales/recurring"),
  pending: () => apiClient.get<RecurringDue[]>("/sales/recurring/pending"),
  create: (d: unknown) => apiClient.post<RecurringInvoice>("/sales/recurring", d),
  update: (id: string, d: unknown) => apiClient.put<RecurringInvoice>(`/sales/recurring/${id}`, d),
  setActive: (id: string, active: boolean) => apiClient.post<RecurringInvoice>(`/sales/recurring/${id}/active`, { active }),
  issue: (dueId: string, d: { invoiceDate: string; fiscalPeriodId: string; lines?: RecurringLine[] }) => apiClient.post<RecurringDue>(`/sales/recurring/pending/${dueId}/issue`, d),
  skip: (dueId: string) => apiClient.post<RecurringDue>(`/sales/recurring/pending/${dueId}/skip`),
  prepareNow: () => apiClient.post<number>("/sales/recurring/prepare-now"),
};

export interface SalesOrder {
  id: string; orderNumber: string; orderDate: string; deliveryDate: string | null; customerId: string; customerName: string; customerPhone: string | null; status: number;
  deliveryAddress: string | null; notes: string | null; subTotal: number; vatAmount: number; totalAmount: number; quotationId: string | null; invoiceId: string | null; deliveredBy: string | null; lines: TradeLine[];
}
export const SalesOrdersApi = {
  getAll: () => apiClient.get<SalesOrder[]>("/sales/orders"),
  create: (d: unknown) => apiClient.post<SalesOrder>("/sales/orders", d),
  update: (id: string, d: unknown) => apiClient.put<SalesOrder>(`/sales/orders/${id}`, d),
  fromQuotation: (quotationId: string) => apiClient.post<SalesOrder>(`/sales/orders/from-quotation/${quotationId}`),
  confirm: (id: string) => apiClient.post<SalesOrder>(`/sales/orders/${id}/confirm`),
  delivered: (id: string) => apiClient.post<SalesOrder>(`/sales/orders/${id}/delivered`),
  cancel: (id: string) => apiClient.post<SalesOrder>(`/sales/orders/${id}/cancel`),
  convert: (id: string, d: { invoiceDate: string; fiscalPeriodId: string; paymentTerm: number }) => apiClient.post<SalesOrder>(`/sales/orders/${id}/convert`, d),
};

export interface PortalLinkStatus { hasActiveLink: boolean; expiresAtUtc: string | null; lastViewedAtUtc: string | null; viewCount: number }
export const CustomerPortalAdminApi = {
  status: (customerId: string) => apiClient.get<PortalLinkStatus>(`/sales/customers/${customerId}/portal`),
  create: (customerId: string, days?: number) => apiClient.post<{ token: string; expiresAtUtc: string }>(`/sales/customers/${customerId}/portal`, { days: days ?? null }),
  revoke: (customerId: string) => apiClient.delete(`/sales/customers/${customerId}/portal`),
};

export interface WorkOrderLine { lineType: number; description: string; quantity: number; unitPrice: number; lineTotal?: number; vatRate: number | null; itemId: string | null }
export interface WorkOrder {
  id: string; orderNumber: string; receivedDate: string; expectedDate: string | null; customerId: string; customerName: string; customerPhone: string | null; deviceName: string; serialNumber: string | null;
  problem: string; diagnosis: string | null; technicianName: string | null; estimatedCost: number | null; notes: string | null; status: number; subTotal: number; vatAmount: number; totalAmount: number; invoiceId: string | null;
  lines: WorkOrderLine[]; events: { status: number; note: string | null; byName: string | null; atUtc: string }[];
}
export const WorkOrdersApi = {
  getAll: () => apiClient.get<WorkOrder[]>("/sales/work-orders"),
  create: (d: unknown) => apiClient.post<WorkOrder>("/sales/work-orders", d),
  update: (id: string, d: unknown) => apiClient.put<WorkOrder>(`/sales/work-orders/${id}`, d),
  setStatus: (id: string, status: number, note?: string) => apiClient.post<WorkOrder>(`/sales/work-orders/${id}/status`, { status, note: note || null }),
  deliver: (id: string, d: { invoiceDate: string; fiscalPeriodId: string; paymentTerm: number; warehouseId?: string | null }) => apiClient.post<WorkOrder>(`/sales/work-orders/${id}/deliver`, d),
  deliverFree: (id: string) => apiClient.post<WorkOrder>(`/sales/work-orders/${id}/deliver-free`),
};
