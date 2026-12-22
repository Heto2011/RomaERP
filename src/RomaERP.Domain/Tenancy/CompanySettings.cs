using RomaERP.Domain.Common;
using RomaERP.Domain.EInvoicing;

namespace RomaERP.Domain.Tenancy;

/// <summary>Single-row settings living inside each tenant's own database (company profile, country, tax).</summary>
public class CompanySettings : AuditableEntity
{
    public string CompanyNameAr { get; set; } = string.Empty;
    public string CompanyNameEn { get; set; } = string.Empty;
    public Country Country { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    /// <summary>Printed under the company name on invoices and payslips. The owner edits these from the company profile page.</summary>
    public string? CommercialRegisterNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Phone { get; set; }
    public decimal VatRate { get; set; }

    /// <summary>When on, selling or issuing an item from a branch needs that branch to hold enough of it (its own stock), not just the
    /// company as a whole. Off by default, so existing companies keep working as they always have.</summary>
    public bool EnforceBranchStock { get; set; }
    public string DefaultCurrency { get; set; } = "EGP";

    /// <summary>Days per month used to derive a daily salary rate for unpaid-leave payroll deductions
    /// (BasicSalary ÷ this). Configurable since labor conventions differ by country.</summary>
    public int PayrollDaysPerMonth { get; set; } = 30;

    /// <summary>Off by default — GOSI (Saudi General Organization for Social Insurance) only applies to a
    /// Saudi-registered company. When enabled, payroll auto-computes the Annuities withholding/contribution
    /// for every employee marked Employee.IsSaudiNational. The three rates below default to the commonly
    /// published 2024 GOSI percentages but MUST be verified against the current official GOSI rate schedule
    /// before relying on them for real filings — they're editable here for exactly that reason.</summary>
    public bool GosiEnabled { get; set; }
    /// <summary>Employee-side Annuities branch contribution, withheld from net pay (% of basic salary).</summary>
    public decimal GosiEmployeeRatePercent { get; set; } = 9.75m;
    /// <summary>Employer-side Annuities branch contribution — a company cost, not deducted from the employee (% of basic salary).</summary>
    public decimal GosiEmployerAnnuitiesRatePercent { get; set; } = 9.75m;
    /// <summary>Employer-side Occupational Hazards branch contribution — a company cost, not deducted from the employee (% of basic salary).</summary>
    public decimal GosiEmployerHazardsRatePercent { get; set; } = 2.0m;
    /// <summary>Applies to employees NOT marked IsSaudiNational — under GOSI, a non-Saudi/resident employee
    /// pays nothing and is only covered by the employer-paid Occupational Hazards branch (no Annuities or
    /// SANED). A company cost, not deducted from the employee (% of basic salary).</summary>
    public decimal GosiNonSaudiEmployerHazardsRatePercent { get; set; } = 2.0m;

    // ----- Ordering from the guest's phone through the QR code on a table (off by default) -----
    public bool QrOrderingEnabled { get; set; }
    /// <summary>The branch/warehouse that orders sent by phone are taken from.</summary>
    public Guid? QrOrderWarehouseId { get; set; }
    /// <summary>Where the restaurant is. A phone order is only accepted from inside <see cref="QrOrderRadiusMeters"/> of this point.</summary>
    public double? RestaurantLatitude { get; set; }
    public double? RestaurantLongitude { get; set; }
    public int QrOrderRadiusMeters { get; set; } = 50;
    /// <summary>The secret every table code is made from. Changing it makes all printed codes stop working at once.</summary>
    public string? QrSecret { get; set; }
    public DateTime? QrSecretChangedAtUtc { get; set; }

    // ----- Restaurant loyalty programme (off by default) -----
    public bool LoyaltyEnabled { get; set; }
    /// <summary>Amount a customer spends (after discounts, before VAT) to earn one point.</summary>
    public decimal LoyaltySpendPerPoint { get; set; } = 10m;
    /// <summary>Discount value of one point when redeemed.</summary>
    public decimal LoyaltyPointValue { get; set; } = 0.5m;
    /// <summary>Smallest number of points that can be redeemed in one order.</summary>
    public int LoyaltyMinRedeemPoints { get; set; } = 20;

    // ----- Guernsey payroll (used only when Country is Guernsey). All editable: the defaults are the published 2026 figures
    // and must be confirmed against the Guernsey Revenue Service and Social Security Department. -----
    /// <summary>Flat income tax rate (% of pay above the personal allowance).</summary>
    public decimal GgIncomeTaxRatePercent { get; set; } = 20m;
    /// <summary>Tax-free personal allowance per year, applied to every employee (single-person figure).</summary>
    public decimal GgPersonalAllowanceAnnual { get; set; } = 15_200m;
    public decimal GgEmployeeSocialRatePercent { get; set; } = 7m;
    public decimal GgEmployerSocialRatePercent { get; set; } = 7.1m;
    /// <summary>Monthly pay above which no more social insurance is charged (zero = no ceiling).</summary>
    public decimal GgSocialMonthlyUpperLimit { get; set; } = 15_717m;

    // ----- E-invoicing (government tax authority integration) -----
    public EInvoicingProvider EInvoicingProvider { get; set; } = EInvoicingProvider.None;
    public EInvoicingEnvironment EInvoicingEnvironment { get; set; } = EInvoicingEnvironment.Sandbox;
    public string? EInvoicingClientId { get; set; }
    /// <summary>Encrypted at rest via ISecretProtector — never stored or returned in plain text.</summary>
    public string? EInvoicingClientSecretEncrypted { get; set; }
    /// <summary>ZATCA only: the CSID certificate (PEM) issued by ZATCA during onboarding. Encrypted at rest.</summary>
    public string? EInvoicingCertificateEncrypted { get; set; }
    /// <summary>ZATCA only: the secp256k1 private key used to sign invoices. Encrypted at rest.</summary>
    public string? EInvoicingPrivateKeyEncrypted { get; set; }
    /// <summary>ZATCA only: base64 hash of the last successfully submitted invoice, chained into the next invoice's PIH.</summary>
    public string? EInvoicingLastInvoiceHash { get; set; }
    /// <summary>ZATCA only: running count of invoices submitted, used as the next invoice's ICV (Invoice Counter Value).</summary>
    public int EInvoicingSubmittedCount { get; set; }

    // ----- ZATCA CSID onboarding wizard (Create CSR → Compliance CSID → Compliance Checks → Production CSID) -----
    public ZatcaOnboardingStage EInvoicingZatcaOnboardingStage { get; set; } = ZatcaOnboardingStage.NotStarted;
    /// <summary>15-digit VAT/organization identifier for the CSR — starts and ends with '3'. Distinct from the
    /// general TaxRegistrationNumber field since ZATCA validates this exact format for the certificate subject.</summary>
    public string? EInvoicingZatcaOrganizationIdentifier { get; set; }
    public string? EInvoicingZatcaSolutionName { get; set; }
    public string? EInvoicingZatcaModel { get; set; }
    public string? EInvoicingZatcaDeviceSerialNumber { get; set; }
    public string? EInvoicingZatcaOrganizationUnitName { get; set; }
    public string? EInvoicingZatcaAddress { get; set; }
    public string? EInvoicingZatcaBusinessCategory { get; set; }
    /// <summary>4-digit bitmask, e.g. "1100" for Standard+Simplified. Defaults to both.</summary>
    public string EInvoicingZatcaInvoiceType { get; set; } = "1100";
    /// <summary>The CSR itself — not confidential (it's sent to ZATCA and contains only the public key), so
    /// stored in plain text unlike the certificate/private key/secret fields above.</summary>
    public string? EInvoicingZatcaCsrPem { get; set; }
    public string? EInvoicingZatcaComplianceRequestId { get; set; }
}
