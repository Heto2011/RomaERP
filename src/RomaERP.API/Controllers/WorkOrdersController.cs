using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RomaERP.Application.Common;
using RomaERP.Application.Sales.DTOs;
using RomaERP.Application.Sales.Services;

namespace RomaERP.API.Controllers;

/// <summary>Repair jobs. Anyone with the Sales module may receive and follow a device; billing it is for the owner and the accountant.</summary>
[ApiController]
[Authorize(Policy = ModulePermissions.SalesPolicy)]
[Route("api/sales/work-orders")]
public class WorkOrdersController : ControllerBase
{
    private readonly IWorkOrderService _svc;
    public WorkOrdersController(IWorkOrderService svc) { _svc = svc; }

    [HttpGet] public async Task<ActionResult<List<WorkOrderDto>>> GetAll(CancellationToken ct) => Ok(await _svc.GetAllAsync(ct));
    [HttpGet("{id:guid}")] public async Task<ActionResult<WorkOrderDto>> Get(Guid id, CancellationToken ct) => Ok(await _svc.GetAsync(id, ct));
    [HttpPost] public async Task<ActionResult<WorkOrderDto>> Create(SaveWorkOrderDto dto, CancellationToken ct) => Ok(await _svc.CreateAsync(dto, ct));
    [HttpPut("{id:guid}")] public async Task<ActionResult<WorkOrderDto>> Update(Guid id, SaveWorkOrderDto dto, CancellationToken ct) => Ok(await _svc.UpdateAsync(id, dto, ct));
    [HttpPost("{id:guid}/status")] public async Task<ActionResult<WorkOrderDto>> SetStatus(Guid id, SetWorkOrderStatusDto dto, CancellationToken ct) => Ok(await _svc.SetStatusAsync(id, dto, ct));
    [HttpPost("{id:guid}/deliver")] [Authorize(Roles = "Admin,Accountant")] public async Task<ActionResult<WorkOrderDto>> Deliver(Guid id, ConvertWorkOrderDto dto, CancellationToken ct) => Ok(await _svc.InvoiceAndDeliverAsync(id, dto, ct));
    [HttpPost("{id:guid}/deliver-free")] [Authorize(Roles = "Admin,Accountant")] public async Task<ActionResult<WorkOrderDto>> DeliverFree(Guid id, CancellationToken ct) => Ok(await _svc.DeliverWithoutInvoiceAsync(id, ct));
}
