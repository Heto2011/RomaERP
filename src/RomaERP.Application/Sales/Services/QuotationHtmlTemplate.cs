using System.Globalization;
using System.Net;
using System.Text;
using RomaERP.Domain.Sales;
using RomaERP.Domain.Tenancy;

namespace RomaERP.Application.Sales.Services;

/// <summary>The printable offer (price quotation), rendered to PDF like the invoices. It carries the company's own details under its name,
/// the lines, the totals, the validity date and the terms. Every user-supplied string is HTML-encoded before it goes into the page.</summary>
public static class QuotationHtmlTemplate
{
    public static string Build(SalesQuotation q, CompanySettings settings)
    {
        var culture = CultureInfo.InvariantCulture;
        string Money(decimal amount) => amount.ToString("N2", culture);
        string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
        var currency = Enc(settings.DefaultCurrency);
        const string accent = "#0f6b57";

        var rows = new StringBuilder();
        foreach (var l in q.Lines.OrderBy(l => l.LineNumber))
        {
            rows.Append("<tr>");
            rows.Append($"<td class=\"num\">{l.LineNumber}</td>");
            rows.Append($"<td>{Enc(l.Description)}</td>");
            rows.Append($"<td class=\"num\">{l.Quantity.ToString("0.####", culture)}</td>");
            rows.Append($"<td class=\"num\">{Money(l.UnitPrice)}</td>");
            rows.Append($"<td class=\"num\">{Money(l.LineTotal)}</td>");
            rows.Append("</tr>");
        }

        var taxLine = string.IsNullOrWhiteSpace(settings.TaxRegistrationNumber) ? string.Empty : $"<p class=\"company-tax\">الرقم الضريبي: {Enc(settings.TaxRegistrationNumber)}</p>";
        var validLine = q.ValidUntil is { } v ? $"<br />صالح لغاية: <b>{v:yyyy-MM-dd}</b>" : string.Empty;
        var notesBox = string.IsNullOrWhiteSpace(q.Notes) ? string.Empty : $"<div class=\"box\"><strong>ملاحظات:</strong> {Enc(q.Notes)}</div>";
        var termsBox = string.IsNullOrWhiteSpace(q.Terms) ? string.Empty : $"<div class=\"box\"><strong>الشروط:</strong><br />{Enc(q.Terms).Replace("\n", "<br />")}</div>";

        return $$"""
            <!doctype html>
            <html dir="rtl" lang="ar">
            <head>
            <meta charset="utf-8" />
            <style>
                @page { size: A4; margin: 0; }
                * { box-sizing: border-box; }
                body { font-family: "Segoe UI", Tahoma, Arial, sans-serif; color: #1a1a1a; margin: 0; font-size: 13px; }
                .page { padding: 24px 28px; }
                .header { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 3px solid {{accent}}; padding-bottom: 14px; margin-bottom: 18px; }
                .company-name { font-size: 22px; font-weight: 700; color: {{accent}}; margin: 0 0 4px; }
                .company-name-en { font-size: 13px; color: #666; margin: 0; }
                .company-tax { font-size: 12px; color: #444; margin: 4px 0 0; }
                .doc-title { text-align: left; }
                .doc-title h1 { font-size: 20px; margin: 0; color: {{accent}}; }
                .doc-meta { font-size: 12px; color: #444; margin-top: 6px; line-height: 1.8; }
                .customer-box { background: #f5f6f7; border-radius: 6px; padding: 12px 16px; margin-bottom: 18px; }
                .customer-box .label { font-size: 11px; color: #777; margin-bottom: 2px; }
                .customer-box .name { font-size: 15px; font-weight: 600; }
                .box { background: #f5f6f7; border-radius: 6px; padding: 10px 16px; margin-bottom: 14px; font-size: 12.5px; line-height: 1.7; }
                table { width: 100%; border-collapse: collapse; margin-bottom: 18px; }
                thead th { background: {{accent}}; color: #fff; padding: 8px 10px; font-size: 12px; text-align: right; }
                thead th.num, td.num { text-align: center; }
                tbody td { padding: 7px 10px; border-bottom: 1px solid #e5e5e5; font-size: 12.5px; }
                .totals { width: 280px; margin-inline-start: auto; }
                .totals table { margin-bottom: 0; }
                .totals td { padding: 6px 10px; font-size: 13px; border: none; }
                .totals tr.grand-total td { font-weight: 700; font-size: 15px; border-top: 2px solid {{accent}}; padding-top: 10px; }
                .footer { margin-top: 30px; text-align: center; font-size: 10.5px; color: #999; }
            </style>
            </head>
            <body>
                <div class="page">
                    <div class="header">
                        <div>
                            <p class="company-name">{{Enc(settings.CompanyNameAr)}}</p>
                            <p class="company-name-en">{{Enc(settings.CompanyNameEn)}}</p>
                            {{taxLine}}
                            {{RomaERP.Application.Common.CompanyHeaderHtml.ContactLines(settings)}}
                        </div>
                        <div class="doc-title">
                            <h1>عرض سعر</h1>
                            <div class="doc-meta">
                                رقم العرض: <b>{{Enc(q.QuotationNumber)}}</b><br />
                                التاريخ: <b>{{q.QuotationDate:yyyy-MM-dd}}</b>{{validLine}}
                            </div>
                        </div>
                    </div>

                    <div class="customer-box">
                        <div class="label">العميل</div>
                        <div class="name">{{Enc(q.Customer?.NameAr)}}</div>
                    </div>

                    <table>
                        <thead>
                            <tr>
                                <th class="num">#</th>
                                <th>البيان</th>
                                <th class="num">الكمية</th>
                                <th class="num">سعر الوحدة</th>
                                <th class="num">الإجمالي</th>
                            </tr>
                        </thead>
                        <tbody>
                            {{rows}}
                        </tbody>
                    </table>

                    <div class="totals">
                        <table>
                            <tr><td>الصافي</td><td class="num">{{Money(q.SubTotal)}} {{currency}}</td></tr>
                            <tr><td>الضريبة</td><td class="num">{{Money(q.VatAmount)}} {{currency}}</td></tr>
                            <tr class="grand-total"><td>الإجمالي</td><td class="num">{{Money(q.TotalAmount)}} {{currency}}</td></tr>
                        </table>
                    </div>

                    {{notesBox}}
                    {{termsBox}}

                    <div class="footer">تم إصدار عرض السعر ده عن طريق نظام RomaERP</div>
                </div>
            </body>
            </html>
            """;
    }
}
