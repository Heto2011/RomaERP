using RomaERP.Domain.Common;
using RomaERP.Domain.Inventory;

namespace RomaERP.Domain.Sales;

public enum WorkOrderStatus { Received = 1, InRepair = 2, WaitingParts = 3, Ready = 4, Delivered = 5, Cancelled = 6 }
public enum WorkOrderLineType { Labor = 1, Part = 2 }

/// <summary>A device or job a customer brings in for repair or service (a maintenance centre, a workshop). It has no accounting and does not move stock: both happen when the order is invoiced, through the normal invoice service.</summary>
public class WorkOrder : AuditableEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public DateTime? ExpectedDate { get; set; }

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>What was brought in (for example "Samsung washing machine").</summary>
    public string DeviceName { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    /// <summary>What the customer says is wrong.</summary>
    public string Problem { get; set; } = string.Empty;
    /// <summary>What the technician found and did.</summary>
    public string? Diagnosis { get; set; }
    public string? TechnicianName { get; set; }
    public decimal? EstimatedCost { get; set; }
    public string? Notes { get; set; }

    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Received;
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public Guid? InvoiceId { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    public ICollection<WorkOrderLine> Lines { get; set; } = new List<WorkOrderLine>();
    public ICollection<WorkOrderEvent> Events { get; set; } = new List<WorkOrderEvent>();
}

public class WorkOrderLine : BaseEntity
{
    public Guid WorkOrderId { get; set; }
    public WorkOrder? WorkOrder { get; set; }

    public int LineNumber { get; set; }
    public WorkOrderLineType LineType { get; set; } = WorkOrderLineType.Labor;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }

    /// <summary>A spare part taken from stock: the invoice issues it.</summary>
    public Guid? ItemId { get; set; }
    public Item? Item { get; set; }
}

/// <summary>One step in the life of a work order: who moved it to which status and when.</summary>
public class WorkOrderEvent : BaseEntity
{
    public Guid WorkOrderId { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public WorkOrderStatus Status { get; set; }
    public string? Note { get; set; }
    public string? ByName { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}
