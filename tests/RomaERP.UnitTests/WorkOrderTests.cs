using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Application.Sales.DTOs;
using RomaERP.Application.Sales.Services;
using RomaERP.Domain.Common;
using RomaERP.Domain.Sales;
using RomaERP.Infrastructure.Persistence;
using Xunit;

namespace RomaERP.UnitTests;

public class WorkOrderTests
{
    private class Who : ICurrentUserService { public string? UserId => "u1"; public string? UserName => "أحمد"; }
    private record Rig(WorkOrderService Svc, ApplicationDbContext C, AssistantActionServiceTests.FakeSales Fake, Customer Cust);

    private static async Task<Rig> BuildAsync()
    {
        var c = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var cust = new Customer { Code = "C1", NameAr = "منى", NameEn = "Mona", Mobile = "0100" };
        c.Customers.Add(cust); await c.SaveChangesAsync();
        var proxy = DispatchProxy.Create<ISalesService, AssistantActionServiceTests.FakeSales>();
        return new Rig(new WorkOrderService(c, proxy, new Who()), c, (AssistantActionServiceTests.FakeSales)(object)proxy, cust);
    }
    private static SaveWorkOrderDto W(Guid cust) => new() { CustomerId = cust, ReceivedDate = new DateTime(2026, 3, 1), DeviceName = "غسالة سامسونج", SerialNumber = "SN-1", Problem = "مش بتفتح", TechnicianName = "كريم" };
    private static SetWorkOrderStatusDto S(WorkOrderStatus s) => new() { Status = s };
    private static ConvertWorkOrderDto Conv() => new() { InvoiceDate = new DateTime(2026, 3, 9), FiscalPeriodId = Guid.NewGuid(), PaymentTerm = PaymentTerm.Cash };

    [Fact]
    public async Task ReceivingADevice_NeedsNoLines_IsNumbered_AndStartsTheTimeline()
    {
        var r = await BuildAsync();
        var o = await r.Svc.CreateAsync(W(r.Cust.Id));
        Assert.Equal("WO-000001", o.OrderNumber); Assert.Equal(WorkOrderStatus.Received, o.Status); Assert.Equal(0m, o.TotalAmount); Assert.Equal("0100", o.CustomerPhone);
        var e = Assert.Single(o.Events); Assert.Equal("أحمد", e.ByName);
        Assert.Empty(await r.C.JournalEntries.ToListAsync()); Assert.Null(r.Fake.Created);
    }

    [Fact]
    public async Task TheJobMovesOnlyAlongTheRightSteps_AndEveryStepIsKeptWithWhoDidIt()
    {
        var r = await BuildAsync();
        var o = await r.Svc.CreateAsync(W(r.Cust.Id));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.Ready)));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.Delivered)));
        await r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.InRepair));
        await r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.WaitingParts));
        await r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.InRepair));
        var ready = await r.Svc.SetStatusAsync(o.Id, new SetWorkOrderStatusDto { Status = WorkOrderStatus.Ready, Note = "اتصلحت" });
        Assert.Equal(5, ready.Events.Count); Assert.Equal("اتصلحت", ready.Events.Last().Note);
    }

    [Fact]
    public async Task Delivering_BillsThroughTheInvoiceService_OnlyWhenReady_AndOnlyOnce()
    {
        var r = await BuildAsync();
        var o = await r.Svc.CreateAsync(W(r.Cust.Id));
        var dto = W(r.Cust.Id);
        dto.Lines.Add(new WorkOrderLineInputDto { LineType = WorkOrderLineType.Labor, Description = "أجرة", Quantity = 1, UnitPrice = 300, VatRate = 0 });
        dto.Lines.Add(new WorkOrderLineInputDto { LineType = WorkOrderLineType.Part, Description = "طرمبة", Quantity = 1, UnitPrice = 450, VatRate = 0, ItemId = Guid.NewGuid() });
        var up = await r.Svc.UpdateAsync(o.Id, dto);
        Assert.Equal(750m, up.TotalAmount);
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.InvoiceAndDeliverAsync(o.Id, Conv()));
        await r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.InRepair)); await r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.Ready));
        var done = await r.Svc.InvoiceAndDeliverAsync(o.Id, Conv());
        Assert.Equal(WorkOrderStatus.Delivered, done.Status); Assert.NotNull(done.InvoiceId);
        Assert.Equal(2, r.Fake.Created!.Lines.Count); Assert.NotNull(r.Fake.Created.Lines[1].ItemId); Assert.Contains("WO-000001", r.Fake.Created.Notes);
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.InvoiceAndDeliverAsync(o.Id, Conv()));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.UpdateAsync(o.Id, dto));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.SetStatusAsync(o.Id, S(WorkOrderStatus.Cancelled)));
    }

    [Fact]
    public async Task WarrantyRepair_CanBeHandedBackWithoutAnInvoice_ButOnlyWhenNothingIsCharged()
    {
        var r = await BuildAsync();
        var free = await r.Svc.CreateAsync(W(r.Cust.Id));
        await r.Svc.SetStatusAsync(free.Id, S(WorkOrderStatus.InRepair)); await r.Svc.SetStatusAsync(free.Id, S(WorkOrderStatus.Ready));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.InvoiceAndDeliverAsync(free.Id, Conv()));
        var d = await r.Svc.DeliverWithoutInvoiceAsync(free.Id);
        Assert.Equal(WorkOrderStatus.Delivered, d.Status); Assert.Null(d.InvoiceId);
        var paid = await r.Svc.CreateAsync(W(r.Cust.Id));
        var dto = W(r.Cust.Id); dto.Lines.Add(new WorkOrderLineInputDto { Description = "أجرة", Quantity = 1, UnitPrice = 100, VatRate = 0 });
        await r.Svc.UpdateAsync(paid.Id, dto);
        await r.Svc.SetStatusAsync(paid.Id, S(WorkOrderStatus.InRepair)); await r.Svc.SetStatusAsync(paid.Id, S(WorkOrderStatus.Ready));
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.DeliverWithoutInvoiceAsync(paid.Id));
    }

    [Fact]
    public async Task Save_RefusesBadInput_AndAStockItemIsKeptOnlyOnAPartLine()
    {
        var r = await BuildAsync();
        var a = W(r.Cust.Id); a.DeviceName = " ";
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.CreateAsync(a));
        var b = W(r.Cust.Id); b.Problem = "";
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.CreateAsync(b));
        var c = W(r.Cust.Id); c.ExpectedDate = new DateTime(2026, 2, 1);
        await Assert.ThrowsAsync<ValidationAppException>(() => r.Svc.CreateAsync(c));
        await Assert.ThrowsAsync<NotFoundException>(() => r.Svc.CreateAsync(W(Guid.NewGuid())));
        var d = W(r.Cust.Id); d.Lines.Add(new WorkOrderLineInputDto { LineType = WorkOrderLineType.Labor, Description = "أجرة", UnitPrice = 10, ItemId = Guid.NewGuid() });
        var o = await r.Svc.CreateAsync(d);
        Assert.Null(o.Lines[0].ItemId);
    }
}
