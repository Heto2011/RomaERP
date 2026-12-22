using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Application.HR.DTOs;
using RomaERP.Application.HR.Services.Uk;
using RomaERP.Domain.HR;

namespace RomaERP.Application.HR.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IApplicationDbContext _context;

    public EmployeeService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<EmployeeDto>> GetAllAsync(CancellationToken ct = default)
    {
        var employees = await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .Include(e => e.WorkLocation)
            .Where(e => !e.IsDeleted)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(ct);

        return employees.Select(Map).ToList();
    }

    public async Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var employee = await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .Include(e => e.WorkLocation)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        return Map(employee);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct = default)
    {
        var codeExists = await _context.Employees.AnyAsync(e => e.EmployeeCode == dto.EmployeeCode && !e.IsDeleted, ct);
        if (codeExists)
            throw new ValidationAppException($"كود الموظف '{dto.EmployeeCode}' مستخدم بالفعل.");

        await ValidateDepartmentAndPosition(dto.DepartmentId, dto.PositionId, ct);

        var employee = new Employee
        {
            EmployeeCode = dto.EmployeeCode.Trim(),
            FullNameAr = dto.FullNameAr.Trim(),
            FullNameEn = dto.FullNameEn.Trim(),
            NationalId = dto.NationalId,
            BirthDate = dto.BirthDate,
            Gender = dto.Gender,
            MaritalStatus = dto.MaritalStatus,
            HireDate = dto.HireDate,
            DepartmentId = dto.DepartmentId,
            PositionId = dto.PositionId,
            BasicSalary = dto.BasicSalary,
            Email = dto.Email,
            Phone = dto.Phone,
            Address = dto.Address,
            BankAccountNumber = dto.BankAccountNumber,
            Iban = dto.Iban,
            WorkLocationId = dto.WorkLocationId,
            Nationality = NormalizeNationality(dto.Nationality),
            IsSaudiNational = ResolveIsSaudi(dto),
            AnnualLeaveDaysPerYear = dto.AnnualLeaveDaysPerYear,
            EmploymentStatus = EmploymentStatus.Active
        };
        ApplyUkPayrollDetails(employee, dto);

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(ct);

        return await GetByIdAsync(employee.Id, ct);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto dto, CancellationToken ct = default)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        await ValidateDepartmentAndPosition(dto.DepartmentId, dto.PositionId, ct);

        employee.FullNameAr = dto.FullNameAr.Trim();
        employee.FullNameEn = dto.FullNameEn.Trim();
        employee.NationalId = dto.NationalId;
        employee.BirthDate = dto.BirthDate;
        employee.Gender = dto.Gender;
        employee.MaritalStatus = dto.MaritalStatus;
        employee.HireDate = dto.HireDate;
        employee.DepartmentId = dto.DepartmentId;
        employee.PositionId = dto.PositionId;
        employee.BasicSalary = dto.BasicSalary;
        employee.Email = dto.Email;
        employee.Phone = dto.Phone;
        employee.Address = dto.Address;
        employee.BankAccountNumber = dto.BankAccountNumber;
        employee.Iban = dto.Iban;
        employee.WorkLocationId = dto.WorkLocationId;
        employee.Nationality = NormalizeNationality(dto.Nationality);
        employee.IsSaudiNational = ResolveIsSaudi(dto);
        employee.AnnualLeaveDaysPerYear = dto.AnnualLeaveDaysPerYear;
        employee.EmploymentStatus = dto.EmploymentStatus;
        employee.TerminationDate = dto.TerminationDate;
        ApplyUkPayrollDetails(employee, dto);

        await _context.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        var hasPayroll = await _context.PayrollRunLines.AnyAsync(l => l.EmployeeId == id, ct);
        if (hasPayroll)
            throw new ValidationAppException("لا يمكن حذف موظف له سجلات رواتب.");

        employee.IsDeleted = true;
        await _context.SaveChangesAsync(ct);
    }

    public async Task<EmployeeDto?> GetMyProfileAsync(Guid applicationUserId, CancellationToken ct = default)
    {
        var employee = await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .Include(e => e.WorkLocation)
            .FirstOrDefaultAsync(e => e.ApplicationUserId == applicationUserId, ct);

        return employee is null ? null : Map(employee);
    }

    public async Task<EmployeeDto> EnsureMyProfileAsync(Guid applicationUserId, string? fullName, string? email, CancellationToken ct = default)
    {
        var existing = await GetMyProfileAsync(applicationUserId, ct);
        if (existing is not null) return existing;

        var position = await _context.Positions
            .Include(p => p.Department)
            .Where(p => !p.IsDeleted && p.IsActive && p.Department != null && !p.Department.IsDeleted)
            .OrderBy(p => p.Code)
            .FirstOrDefaultAsync(ct);

        if (position is null)
        {
            // A brand-new company has no departments yet (a restaurant that only uses the POS never opens the HR screens),
            // so create a minimal one rather than blocking the cashier.
            var department = new Department { Code = "GEN", NameAr = "عام", NameEn = "General" };
            position = new Position { Code = "STAFF", TitleAr = "موظف", TitleEn = "Staff", Department = department };
            _context.Departments.Add(department);
            _context.Positions.Add(position);
            await _context.SaveChangesAsync(ct);
        }

        var name = string.IsNullOrWhiteSpace(fullName) ? (email ?? "Owner").Split('@')[0] : fullName.Trim();

        var next = await _context.Employees.CountAsync(ct) + 1;
        string code;
        do { code = $"EMP-{next++:000}"; }
        while (await _context.Employees.AnyAsync(e => e.EmployeeCode == code, ct));

        var employee = new Employee
        {
            EmployeeCode = code,
            FullNameAr = name,
            FullNameEn = name,
            HireDate = DateTime.UtcNow.Date,
            DepartmentId = position.DepartmentId,
            PositionId = position.Id,
            BasicSalary = 0,
            Email = email,
            ApplicationUserId = applicationUserId,
            EmploymentStatus = EmploymentStatus.Active,
        };
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(ct);

        return await GetByIdAsync(employee.Id, ct);
    }

    public async Task<EmployeeDto> LinkUserAsync(Guid employeeId, Guid? applicationUserId, CancellationToken ct = default)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new NotFoundException(nameof(Employee), employeeId);

        if (applicationUserId is { } userId)
        {
            var previouslyLinked = await _context.Employees
                .FirstOrDefaultAsync(e => e.ApplicationUserId == userId && e.Id != employeeId, ct);
            if (previouslyLinked is not null)
                previouslyLinked.ApplicationUserId = null;
        }

        employee.ApplicationUserId = applicationUserId;
        await _context.SaveChangesAsync(ct);
        return await GetByIdAsync(employeeId, ct);
    }

    public async Task<EmployeeDto> SetFaceReferencePhotoAsync(Guid employeeId, string storedFileName, CancellationToken ct = default)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new NotFoundException(nameof(Employee), employeeId);

        employee.FaceReferencePhotoPath = storedFileName;
        await _context.SaveChangesAsync(ct);
        return await GetByIdAsync(employeeId, ct);
    }

    /// <summary>Copies the UK payroll details, validating the tax code and National Insurance category so a typo is caught
    /// when the employee is saved rather than when payroll is run.</summary>
    private static void ApplyUkPayrollDetails(Employee employee, CreateEmployeeDto dto)
    {
        var taxCode = string.IsNullOrWhiteSpace(dto.UkTaxCode) ? null : dto.UkTaxCode.Trim().ToUpperInvariant();
        if (taxCode is not null) UkPayrollCalculator.ValidateTaxCode(taxCode);
        var category = string.IsNullOrWhiteSpace(dto.UkNiCategory) ? null : dto.UkNiCategory.Trim().ToUpperInvariant();
        if (category is not null && !UkPayrollCalculator.SupportedNiCategories.Contains(category))
            throw new ValidationAppException($"فئة التأمين الوطني غير مدعومة. المدعوم: {string.Join(", ", UkPayrollCalculator.SupportedNiCategories)}.");
        if (dto.UkPensionEmployeePercent < 0 || dto.UkPensionEmployeePercent > 100 || dto.UkPensionEmployerPercent < 0 || dto.UkPensionEmployerPercent > 100)
            throw new ValidationAppException("نسب المعاش يجب أن تكون بين 0 و100.");

        employee.UkNationalInsuranceNumber = string.IsNullOrWhiteSpace(dto.UkNationalInsuranceNumber) ? null : dto.UkNationalInsuranceNumber.Replace(" ", "").ToUpperInvariant();
        employee.UkTaxCode = taxCode;
        employee.UkNiCategory = category;
        employee.UkStudentLoanPlan = dto.UkStudentLoanPlan;
        employee.UkPostgraduateLoan = dto.UkPostgraduateLoan;
        employee.UkPensionEnrolled = dto.UkPensionEnrolled;
        employee.UkPensionEmployeePercent = dto.UkPensionEmployeePercent;
        employee.UkPensionEmployerPercent = dto.UkPensionEmployerPercent;

        employee.GgSocialSecurityNumber = string.IsNullOrWhiteSpace(dto.GgSocialSecurityNumber) ? null : dto.GgSocialSecurityNumber.Trim();
        employee.GgTaxReference = string.IsNullOrWhiteSpace(dto.GgTaxReference) ? null : dto.GgTaxReference.Trim();
        employee.GgPersonalAllowanceAnnual = dto.GgPersonalAllowanceAnnual is { } allowance && allowance >= 0 ? allowance : null;
    }

    private static string? NormalizeNationality(string? code)
    {
        var c = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(c)) return null;
        // The nationality is stored as a 2-letter country code. Common names are understood too, so a typed "Saudi" is not a server error.
        c = c switch
        {
            "SAUDI" or "SAUDI ARABIA" or "KSA" or "سعودي" or "سعودية" or "السعودية" => "SA",
            "EGYPTIAN" or "EGYPT" or "مصري" or "مصرية" or "مصر" => "EG",
            _ => c,
        };
        if (c.Length != 2)
            throw new ValidationAppException("الجنسية لازم تكون رمز الدولة من حرفين (مثلًا SA أو EG).");
        return c;
    }

    // A chosen nationality decides GOSI eligibility; the legacy flag is only honoured when no nationality is sent.
    private static bool ResolveIsSaudi(CreateEmployeeDto dto)
    {
        var n = NormalizeNationality(dto.Nationality);
        return n is null ? dto.IsSaudiNational : n == "SA";
    }

    private async Task ValidateDepartmentAndPosition(Guid departmentId, Guid positionId, CancellationToken ct)
    {
        var departmentExists = await _context.Departments.AnyAsync(d => d.Id == departmentId && !d.IsDeleted, ct);
        if (!departmentExists)
            throw new NotFoundException(nameof(Department), departmentId);

        var position = await _context.Positions.FirstOrDefaultAsync(p => p.Id == positionId && !p.IsDeleted, ct)
            ?? throw new NotFoundException(nameof(Position), positionId);

        if (position.DepartmentId != departmentId)
            throw new ValidationAppException("الوظيفة المختارة لا تتبع القسم المحدد.");
    }

    private static EmployeeDto Map(Employee e) => new()
    {
        Id = e.Id,
        EmployeeCode = e.EmployeeCode,
        FullNameAr = e.FullNameAr,
        FullNameEn = e.FullNameEn,
        NationalId = e.NationalId,
        BirthDate = e.BirthDate,
        Gender = e.Gender,
        MaritalStatus = e.MaritalStatus,
        HireDate = e.HireDate,
        TerminationDate = e.TerminationDate,
        EmploymentStatus = e.EmploymentStatus,
        DepartmentId = e.DepartmentId,
        DepartmentNameAr = e.Department?.NameAr ?? string.Empty,
        DepartmentNameEn = e.Department?.NameEn ?? string.Empty,
        PositionId = e.PositionId,
        PositionNameAr = e.Position?.TitleAr ?? string.Empty,
        PositionNameEn = e.Position?.TitleEn ?? string.Empty,
        BasicSalary = e.BasicSalary,
        Email = e.Email,
        Phone = e.Phone,
        Address = e.Address,
        BankAccountNumber = e.BankAccountNumber,
        Iban = e.Iban,
        ApplicationUserId = e.ApplicationUserId,
        WorkLocationId = e.WorkLocationId,
        WorkLocationName = e.WorkLocation?.Name,
        HasFaceReferencePhoto = !string.IsNullOrEmpty(e.FaceReferencePhotoPath),
        IsSaudiNational = e.IsSaudiNational,
        Nationality = e.Nationality,
        AnnualLeaveDaysPerYear = e.AnnualLeaveDaysPerYear,
        UkNationalInsuranceNumber = e.UkNationalInsuranceNumber,
        UkTaxCode = e.UkTaxCode,
        UkNiCategory = e.UkNiCategory,
        UkStudentLoanPlan = e.UkStudentLoanPlan,
        UkPostgraduateLoan = e.UkPostgraduateLoan,
        UkPensionEnrolled = e.UkPensionEnrolled,
        UkPensionEmployeePercent = e.UkPensionEmployeePercent,
        UkPensionEmployerPercent = e.UkPensionEmployerPercent,
        GgSocialSecurityNumber = e.GgSocialSecurityNumber,
        GgTaxReference = e.GgTaxReference,
        GgPersonalAllowanceAnnual = e.GgPersonalAllowanceAnnual
    };
}
