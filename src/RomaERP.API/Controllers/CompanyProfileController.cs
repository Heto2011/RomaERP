using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Infrastructure.Persistence.Central;

namespace RomaERP.API.Controllers;

public record CompanyProfileDto(string CompanyNameAr, string CompanyNameEn, string? TaxRegistrationNumber, string? CommercialRegisterNumber, string? Address, string? City, string? Phone);

/// <summary>The company's own name, address, phone, tax and commercial register numbers: what the owner sees on every printed invoice and payslip.
/// Open to every product (HR, POS, Accounting, full), and to the company owner (Admin) only.</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/company-profile")]
public class CompanyProfileController : ControllerBase
{
    private readonly IApplicationDbContext _context;
    private readonly CentralDbContext _central;
    private readonly ITenantContext _tenant;

    public CompanyProfileController(IApplicationDbContext context, CentralDbContext central, ITenantContext tenant)
    {
        _context = context;
        _central = central;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<ActionResult<CompanyProfileDto>> Get(CancellationToken ct)
    {
        var s = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? throw new ValidationAppException("إعدادات الشركة غير موجودة.");
        return Ok(new CompanyProfileDto(s.CompanyNameAr, s.CompanyNameEn, s.TaxRegistrationNumber, s.CommercialRegisterNumber, s.Address, s.City, s.Phone));
    }

    [HttpPut]
    public async Task<ActionResult<CompanyProfileDto>> Update(CompanyProfileDto dto, CancellationToken ct)
    {
        static string? Clean(string? v, int max, string label)
        {
            var t = v?.Trim();
            if (string.IsNullOrEmpty(t)) return null;
            if (t.Length > max) throw new ValidationAppException($"{label} أطول من المسموح ({max} حرف).");
            return t;
        }

        var nameAr = Clean(dto.CompanyNameAr, 200, "اسم الشركة بالعربي");
        var nameEn = Clean(dto.CompanyNameEn, 200, "اسم الشركة بالإنجليزي");
        if (nameAr is null && nameEn is null) throw new ValidationAppException("اكتب اسم الشركة (عربي أو إنجليزي).");
        nameAr ??= nameEn!;   // a company that only has one name still prints both lines
        nameEn ??= nameAr;

        var s = await _context.CompanySettings.FirstOrDefaultAsync(ct)
            ?? throw new ValidationAppException("إعدادات الشركة غير موجودة.");
        s.CompanyNameAr = nameAr;
        s.CompanyNameEn = nameEn;
        s.TaxRegistrationNumber = Clean(dto.TaxRegistrationNumber, 50, "الرقم الضريبي");
        s.CommercialRegisterNumber = Clean(dto.CommercialRegisterNumber, 50, "السجل التجاري");
        s.Address = Clean(dto.Address, 300, "العنوان");
        s.City = Clean(dto.City, 100, "المدينة");
        s.Phone = Clean(dto.Phone, 40, "الهاتف");
        await _context.SaveChangesAsync(ct);

        // The platform's own company list should show the same name the owner now uses.
        var tenant = await _central.Tenants.FirstOrDefaultAsync(t => t.Id == _tenant.TenantId, ct);
        if (tenant is not null)
        {
            tenant.CompanyNameAr = nameAr;
            tenant.CompanyNameEn = nameEn;
            await _central.SaveChangesAsync(ct);
        }
        return Ok(new CompanyProfileDto(s.CompanyNameAr, s.CompanyNameEn, s.TaxRegistrationNumber, s.CommercialRegisterNumber, s.Address, s.City, s.Phone));
    }
}
