using RomaERP.Domain.Common;
using RomaERP.Domain.Sales;

namespace RomaERP.Application.Sales.DTOs;

public class WorkOrderLineInputDto
{
    public WorkOrderLineType LineType { get; set; } = WorkOrderLineType.Labor;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal? VatRate { get; set; }
    public Guid? ItemId { get; set; }
}

public class SaveWorkOrderDto
{
    public Guid CustomerId { get; set; }
    public DateTime ReceivedDate { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public string Problem { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? TechnicianName { get; set; }
    public decimal? EstimatedCost { get; set; }
    public string? Notes { get; set; }
    /// <summary>Not needed when the device is received; the labour and parts are added as the repair goes on.</summary>
    public List<WorkOrderLineInputDto> Lines { get; set; } = new();
}

public class SetWorkOrderStatusDto
{
    public WorkOrderStatus Status { get; set; }
    public string? Note { get; set; }
}

public class ConvertWorkOrderDto
{
    public DateTime InvoiceDate { get; set; }
    public Guid FiscalPeriodId { get; set; }
    public PaymentTerm PaymentTerm { get; set; }
    /// <summary>Required only when a line is a stock part (the invoice issues it).</summary>
    public Guid? WarehouseId { get; set; }
}

public class WorkOrderLineDto
{
    public int LineNumber { get; set; }
    public WorkOrderLineType LineType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public Guid? ItemId { get; set; }
}

public class WorkOrderEventDto
{
    public WorkOrderStatus Status { get; set; }
    public string? Note { get; set; }
    public string? ByName { get; set; }
    public DateTime AtUtc { get; set; }
}

public class WorkOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public string Problem { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? TechnicianName { get; set; }
    public decimal? EstimatedCost { get; set; }
    public string? Notes { get; set; }
    public WorkOrderStatus Status { get; set; }
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public Guid? InvoiceId { get; set; }
    public List<WorkOrderLineDto> Lines { get; set; } = new();
    public List<WorkOrderEventDto> Events { get; set; } = new();
}
