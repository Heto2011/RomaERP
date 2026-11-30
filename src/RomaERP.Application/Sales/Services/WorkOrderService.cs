using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Application.Sales.DTOs;
using RomaERP.Domain.Sales;

namespace RomaERP.Application.Sales.Services;

public interface IWorkOrderService
{
    Task<List<WorkOrderDto>> GetAllAsync(CancellationToken ct = default);
    Task<WorkOrderDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<WorkOrderDto> CreateAsync(SaveWorkOrderDto dto, CancellationToken ct = default);
    Task<WorkOrderDto> UpdateAsync(Guid id, SaveWorkOrderDto dto, CancellationToken ct = default);
    Task<WorkOrderDto> SetStatusAsync(Guid id, SetWorkOrderStatusDto dto, CancellationToken ct = default);
    /// <summary>Hands the device back and bills it through the normal invoice service (which issues any stock parts).</summary>
    Task<WorkOrderDto> InvoiceAndDeliverAsync(Guid id, ConvertWorkOrderDto dto, CancellationToken ct = default);
    /// <summary>Hands the device back with no invoice. Only when there is nothing to charge (a warranty repair).</summary>
    Task<WorkOrderDto> DeliverWithoutInvoiceAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Repair and service jobs for maintenance centres. No accounting and no stock until the invoice; each step of the job is kept with who did it and when.</summary>
public class WorkOrderService : IWorkOrderService
{
    private readonly IApplicationDbContext _c;
    private readonly ISalesService _sales;
    private readonly ICurrentUserService _user;
    public WorkOrderService(IApplicationDbContext c, ISalesService sales, ICurrentUserService user) { _c = c; _sales = sales; _user = user; }

    public async Task<List<WorkOrderDto>> GetAllAsync(CancellationToken ct = default)
        => (await _c.WorkOrders.AsNoTracking().Include(o => o.Customer).Include(o => o.Lines).Include(o => o.Events).Where(o => !o.IsDeleted).OrderByDescending(o => o.ReceivedDate).ThenByDescending(o => o.OrderNumber).Take(500).ToListAsync(ct)).Select(Map).ToList();

    public async Task<WorkOrderDto> GetAsync(Guid id, CancellationToken ct = default) => Map(await LoadAsync(id, false, ct));

    private async Task<WorkOrder> LoadAsync(Guid id, bool track, CancellationToken ct)
    {
        var q = _c.WorkOrders.Include(x => x.Customer).Include(x => x.Lines).Include(x => x.Events).Where(x => x.Id == id && !x.IsDeleted);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(ct) ?? throw new NotFoundException(nameof(WorkOrder), id);
    }

    public async Task<WorkOrderDto> CreateAsync(SaveWorkOrderDto dto, CancellationToken ct = default)
    {
        var o = new WorkOrder { OrderNumber = $"WO-{(await _c.WorkOrders.CountAsync(ct) + 1):D6}" };
        var lines = await FillAsync(o, dto, ct);
        foreach (var l in lines) o.Lines.Add(l);
        o.Events.Add(new WorkOrderEvent { Status = WorkOrderStatus.Received, Note = "استلام الجهاز", ByName = _user.UserName });
        _c.WorkOrders.Add(o);
        await _c.SaveChangesAsync(ct);
        return await GetAsync(o.Id, ct);
    }

    public async Task<WorkOrderDto> UpdateAsync(Guid id, SaveWorkOrderDto dto, CancellationToken ct = default)
    {
        var o = await LoadAsync(id, true, ct);
        if (o.Status is WorkOrderStatus.Delivered or WorkOrderStatus.Cancelled) throw new ValidationAppException("الأمر ده اتسلّم أو اتلغى ومينفعش يتعدّل.");
        var newLines = await FillAsync(o, dto, ct);
        _c.WorkOrderLines.RemoveRange(o.Lines.ToList());
        // New lines go through their own set: a line added to a tracked order's collection with a preset key would be treated as an existing row.
        foreach (var l in newLines) { l.WorkOrderId = o.Id; _c.WorkOrderLines.Add(l); }
        await _c.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private async Task<List<WorkOrderLine>> FillAsync(WorkOrder o, SaveWorkOrderDto dto, CancellationToken ct)
    {
        string? Clean(string? s, int max) { s = s?.Trim(); return string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s; }
        var device = Clean(dto.DeviceName, 200) ?? throw new ValidationAppException("اكتب اسم الجهاز.");
        var problem = Clean(dto.Problem, 1000) ?? throw new ValidationAppException("اكتب العطل اللي العميل بيشتكي منه.");
        if (dto.ExpectedDate is { } e && e.Date < dto.ReceivedDate.Date) throw new ValidationAppException("تاريخ التسليم المتوقع قبل تاريخ الاستلام.");
        if (dto.EstimatedCost is < 0) throw new ValidationAppException("التكلفة التقديرية مينفعش تكون بالسالب.");
        if (dto.Lines.Any(l => string.IsNullOrWhiteSpace(l.Description))) throw new ValidationAppException("اكتب وصف لكل بند.");
        if (dto.Lines.Any(l => l.Quantity <= 0)) throw new ValidationAppException("الكمية لازم تكون أكبر من صفر.");
        if (dto.Lines.Any(l => l.UnitPrice < 0)) throw new ValidationAppException("السعر مينفعش يكون بالسالب.");
        if (dto.Lines.Any(l => l.VatRate is < 0 or > 1)) throw new ValidationAppException("نسبة الضريبة لازم تكون بين 0 و100%.");
        if (!await _c.Customers.AnyAsync(c => c.Id == dto.CustomerId && !c.IsDeleted, ct)) throw new NotFoundException(nameof(Customer), dto.CustomerId);
        var vat = (await _c.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct))?.VatRate ?? 0;
        o.CustomerId = dto.CustomerId; o.ReceivedDate = dto.ReceivedDate.Date; o.ExpectedDate = dto.ExpectedDate?.Date; o.DeviceName = device; o.SerialNumber = Clean(dto.SerialNumber, 100);
        o.Problem = problem; o.Diagnosis = Clean(dto.Diagnosis, 2000); o.TechnicianName = Clean(dto.TechnicianName, 100); o.EstimatedCost = dto.EstimatedCost; o.Notes = Clean(dto.Notes, 1000);
        var n = 0; var built = new List<WorkOrderLine>();
        foreach (var l in dto.Lines)
        {
            var total = Math.Round(l.Quantity * l.UnitPrice, 2); var rate = l.VatRate ?? vat;
            built.Add(new WorkOrderLine { LineNumber = ++n, LineType = l.LineType, Description = l.Description.Trim(), Quantity = l.Quantity, UnitPrice = l.UnitPrice, LineTotal = total, VatRate = rate, VatAmount = Math.Round(total * rate, 2), ItemId = l.LineType == WorkOrderLineType.Part ? l.ItemId : null });
        }
        o.SubTotal = built.Sum(l => l.LineTotal);
        o.VatAmount = built.GroupBy(l => l.VatRate).Sum(g => Math.Round(g.Sum(l => l.LineTotal) * g.Key, 2));
        o.TotalAmount = o.SubTotal + o.VatAmount;
        return built;
    }

    private static bool Allowed(WorkOrderStatus from, WorkOrderStatus to) => (from, to) switch
    {
        (WorkOrderStatus.Received, WorkOrderStatus.InRepair or WorkOrderStatus.Cancelled) => true,
        (WorkOrderStatus.InRepair, WorkOrderStatus.WaitingParts or WorkOrderStatus.Ready or WorkOrderStatus.Cancelled) => true,
        (WorkOrderStatus.WaitingParts, WorkOrderStatus.InRepair or WorkOrderStatus.Cancelled) => true,
        (WorkOrderStatus.Ready, WorkOrderStatus.InRepair or WorkOrderStatus.Cancelled) => true,
        _ => false,
    };

    public async Task<WorkOrderDto> SetStatusAsync(Guid id, SetWorkOrderStatusDto dto, CancellationToken ct = default)
    {
        var o = await LoadAsync(id, true, ct);
        if (!Allowed(o.Status, dto.Status)) throw new ValidationAppException("مينفعش تغيّر حالة الأمر بالشكل ده. التسليم بيتم من زر \"سلّم الجهاز\".");
        o.Status = dto.Status;
        var note = dto.Note?.Trim();
        _c.WorkOrderEvents.Add(new WorkOrderEvent { WorkOrderId = o.Id, Status = dto.Status, Note = string.IsNullOrEmpty(note) ? null : note.Length > 500 ? note[..500] : note, ByName = _user.UserName });
        await _c.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<WorkOrderDto> InvoiceAndDeliverAsync(Guid id, ConvertWorkOrderDto dto, CancellationToken ct = default)
    {
        var o = await LoadAsync(id, true, ct);
        if (o.Status != WorkOrderStatus.Ready) throw new ValidationAppException("لازم الأمر يبقى \"جاهز للتسليم\" الأول.");
        if (o.Lines.Count == 0 || o.TotalAmount <= 0) throw new ValidationAppException("مفيش بنود بتتفوتر. أضف الأجرة وقطع الغيار الأول، أو سلّمه من غير فاتورة لو ضمان.");
        var invoice = await _sales.CreateInvoiceAsync(new CreateSalesInvoiceDto
        {
            CustomerId = o.CustomerId, InvoiceDate = dto.InvoiceDate, FiscalPeriodId = dto.FiscalPeriodId, PaymentTerm = dto.PaymentTerm, WarehouseId = dto.WarehouseId,
            Notes = $"أمر الصيانة {o.OrderNumber} - {o.DeviceName}",
            Lines = o.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesInvoiceLineInputDto { Description = l.Description, Quantity = l.Quantity, UnitPrice = l.UnitPrice, VatRate = l.VatRate, ItemId = l.ItemId }).ToList(),
        }, ct);
        o.Status = WorkOrderStatus.Delivered; o.InvoiceId = invoice.Id; o.DeliveredAtUtc = DateTime.UtcNow;
        _c.WorkOrderEvents.Add(new WorkOrderEvent { WorkOrderId = o.Id, Status = WorkOrderStatus.Delivered, Note = "تسليم وفاتورة", ByName = _user.UserName });
        await _c.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<WorkOrderDto> DeliverWithoutInvoiceAsync(Guid id, CancellationToken ct = default)
    {
        var o = await LoadAsync(id, true, ct);
        if (o.Status != WorkOrderStatus.Ready) throw new ValidationAppException("لازم الأمر يبقى \"جاهز للتسليم\" الأول.");
        if (o.TotalAmount > 0) throw new ValidationAppException("في مبلغ على الأمر، فلازم يتفوتر. التسليم من غير فاتورة للضمان (إجمالي صفر) بس.");
        o.Status = WorkOrderStatus.Delivered; o.DeliveredAtUtc = DateTime.UtcNow;
        _c.WorkOrderEvents.Add(new WorkOrderEvent { WorkOrderId = o.Id, Status = WorkOrderStatus.Delivered, Note = "تسليم من غير فاتورة (ضمان)", ByName = _user.UserName });
        await _c.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private static WorkOrderDto Map(WorkOrder o) => new()
    {
        Id = o.Id, OrderNumber = o.OrderNumber, ReceivedDate = o.ReceivedDate, ExpectedDate = o.ExpectedDate, CustomerId = o.CustomerId, CustomerName = o.Customer?.NameAr ?? string.Empty,
        CustomerPhone = o.Customer?.Mobile ?? o.Customer?.Phone, DeviceName = o.DeviceName, SerialNumber = o.SerialNumber, Problem = o.Problem, Diagnosis = o.Diagnosis, TechnicianName = o.TechnicianName,
        EstimatedCost = o.EstimatedCost, Notes = o.Notes, Status = o.Status, SubTotal = o.SubTotal, VatAmount = o.VatAmount, TotalAmount = o.TotalAmount, InvoiceId = o.InvoiceId,
        Lines = o.Lines.OrderBy(l => l.LineNumber).Select(l => new WorkOrderLineDto { LineNumber = l.LineNumber, LineType = l.LineType, Description = l.Description, Quantity = l.Quantity, UnitPrice = l.UnitPrice, LineTotal = l.LineTotal, VatRate = l.VatRate, VatAmount = l.VatAmount, ItemId = l.ItemId }).ToList(),
        Events = o.Events.OrderBy(e => e.AtUtc).Select(e => new WorkOrderEventDto { Status = e.Status, Note = e.Note, ByName = e.ByName, AtUtc = e.AtUtc }).ToList(),
    };
}
