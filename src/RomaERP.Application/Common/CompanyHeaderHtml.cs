using System.Net;
using RomaERP.Domain.Tenancy;

namespace RomaERP.Application.Common;

/// <summary>The company's own details (address, phone, commercial register) as the small lines printed under its name on invoices and payslips.
/// Empty fields print nothing, so a company that has not filled them in sees no blank gaps.</summary>
public static class CompanyHeaderHtml
{
    public static string ContactLines(CompanySettings settings, bool arabic = true)
    {
        string Line(string label, string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : $"<p class=\"company-tax\">{label}: {WebUtility.HtmlEncode(value.Trim())}</p>";
        var place = string.Join("، ", new[] { settings.Address, settings.City }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()));
        return Line(arabic ? "العنوان" : "Address", place)
             + Line(arabic ? "الهاتف" : "Phone", settings.Phone)
             + Line(arabic ? "السجل التجاري" : "Commercial register", settings.CommercialRegisterNumber);
    }
}
