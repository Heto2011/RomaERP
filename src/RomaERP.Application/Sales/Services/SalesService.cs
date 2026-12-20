using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Accounting;
using RomaERP.Application.Accounting.Services;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Application.Sales.DTOs;
using RomaERP.Domain.Accounting;
using RomaERP.Domain.Common;
using RomaERP.Domain.EInvoicing;
using RomaERP.Domain.Inventory;
using RomaERP.Domain.Sales;
using RomaERP.Domain.Tenancy;

namespace RomaERP.Application.Sales.Services;

public class SalesService : ISalesService
{
    private readonly IApplicationDbContext _context;
    private readonly IHtmlToPdfRenderer _pdfRenderer;
    private readonly IExchangeRateService _exchangeRateService;

    private readonly IPlanLimitGuard? _planLimits;

    private readonly RomaERP.Application.Inventory.Services.IBranchStockService? _branchStock;
    private readonly IBranchAccessService? _branchAccess;

    public SalesService(IApplicationDbContext context, IHtmlToPdfRenderer pdfRenderer, IExchangeRateService exchangeRateService, IPlanLimitGuard? planLimits = null,
        RomaERP.Application.Inventory.Services.IBranchStockService? branchStock = null, IBranchAccessService? branchAccess = null)
    {
        _branchStock = branchStock;
        _branchAccess = branchAccess;
        _planLimits = planLimits;
        _context = context;
        _pdfRenderer = pdfRenderer;
        _exchangeRateService = exchangeRateService;
    }

    public async Task<List<CustomerDto>> GetCustomersAsync(CancellationToken ct = default)
    {
        var customers = await _context.Customers.AsNoTracking().OrderBy(c => c.Code).ToListAsync(ct);
        return customers.Select(Map).ToList();
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Code) || string.IsNullOrWhiteSpace(dto.NameAr) || string.IsNullOrWhiteSpace(dto.NameEn))
            throw new ValidationAppException("الكود والاسم بالعربي والإنجليزي مطلوبين.");

        if (await _context.Customers.AnyAsync(c => c.Code == dto.Code, ct))
            throw new ValidationAppException("كود العميل ده مستخدم قبل كده.");

        var customer = new Customer
        {
            Code = dto.Code,
            NameAr = dto.NameAr,
            NameEn = dto.NameEn,
            Phone = dto.Phone,
            Email = dto.Email,
            TaxRegistrationNumber = dto.TaxRegistrationNumber,
            ContactPerson = dto.ContactPerson,
            Mobile = dto.Mobile,
            Address = dto.Address,
            City = dto.City,
            CommercialRegisterNumber = dto.CommercialRegisterNumber,
            Notes = dto.Notes,
            PaymentTermsDays = dto.PaymentTermsDays,
            CreditLimit = dto.CreditLimit,
            IsActive = true
        };
        customer.PaymentTermsDays = Math.Max(0, customer.PaymentTermsDays);
        customer.CreditLimit = Math.Max(0, customer.CreditLimit);

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(ct);

        return Map(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(Guid id, UpdateCustomerDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.NameAr) || string.IsNullOrWhiteSpace(dto.NameEn))
            throw new ValidationAppException("الاسم بالعربي والإنجليزي مطلوبين.");

        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Customer), id);

        customer.NameAr = dto.NameAr;
        customer.NameEn = dto.NameEn;
        customer.Phone = dto.Phone;
        customer.Email = dto.Email;
        customer.TaxRegistrationNumber = dto.TaxRegistrationNumber;
        customer.IsActive = dto.IsActive;
        customer.ContactPerson = dto.ContactPerson;
        customer.Mobile = dto.Mobile;
        customer.Address = dto.Address;
        customer.City = dto.City;
        customer.CommercialRegisterNumber = dto.CommercialRegisterNumber;
        customer.Notes = dto.Notes;
        customer.PaymentTermsDays = dto.PaymentTermsDays;
        customer.CreditLimit = dto.CreditLimit;
        customer.PaymentTermsDays = Math.Max(0, customer.PaymentTermsDays);
        customer.CreditLimit = Math.Max(0, customer.CreditLimit);
        await _context.SaveChangesAsync(ct);
        return Map(customer);
    }

    public async Task<List<SalesInvoiceDto>> GetInvoicesAsync(CancellationToken ct = default)
    {
        var invoices = await _context.SalesInvoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Warehouse)
            .Include(i => i.Lines).ThenInclude(l => l.Item)
            .Include(i => i.Payments)
            .Include(i => i.InstallmentLines)
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.InvoiceNumber)
            .ToListAsync(ct);

        return invoices.Select(Map).ToList();
    }

    public async Task<SalesInvoiceDto> GetInvoiceAsync(Guid id, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(id, ct);
        return Map(invoice);
    }

    public async Task<byte[]> GetInvoicePdfAsync(Guid id, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(id, ct);
        var settings = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(CompanySettings), Guid.Empty);

        var html = SalesInvoiceHtmlTemplate.Build(invoice, settings);
        return await _pdfRenderer.RenderAsync(html, ct);
    }

    public async Task<SalesInvoiceDto> CreateInvoiceAsync(CreateSalesInvoiceDto dto, CancellationToken ct = default)
    {
        if (_planLimits is not null) await _planLimits.EnsureCanCreateInvoiceAsync(ct);
        if (dto.Lines.Count == 0)
            throw new ValidationAppException("لازم يكون في بند واحد على الأقل في الفاتورة.");

        foreach (var line in dto.Lines)
        {
            if (line.Quantity <= 0)
                throw new ValidationAppException("الكمية يجب أن تكون أكبر من صفر.");
            if (line.UnitPrice < 0)
                throw new ValidationAppException("سعر الوحدة لا يمكن أن يكون سالبًا.");
        }

        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId && !c.IsDeleted, ct)
            ?? throw new NotFoundException(nameof(Customer), dto.CustomerId);

        var period = await _context.FiscalPeriods.FirstOrDefaultAsync(p => p.Id == dto.FiscalPeriodId, ct)
            ?? throw new NotFoundException(nameof(FiscalPeriod), dto.FiscalPeriodId);
        if (period.IsClosed)
            throw new ValidationAppException("لا يمكن تسجيل فاتورة لفترة محاسبية مقفلة.");
        if (dto.InvoiceDate.Date < period.StartDate.Date || dto.InvoiceDate.Date > period.EndDate.Date)
            throw new ValidationAppException("تاريخ الفاتورة خارج الفترة المحاسبية المختارة. اختار الفترة اللي بتغطي التاريخ ده.");

        // Pre-validate inventory lines (load items + check stock) before mutating anything.
        var itemLineInputs = dto.Lines.Where(l => l.ItemId.HasValue).ToList();
        Warehouse? warehouse = null;
        var itemsById = new Dictionary<Guid, Item>();
        if (itemLineInputs.Count > 0)
        {
            if (dto.WarehouseId is null)
                throw new ValidationAppException("لازم تحدد المخزن لما تختار صنف من المخزون في بند الفاتورة.");

            warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == dto.WarehouseId && !w.IsDeleted, ct)
                ?? throw new NotFoundException(nameof(Warehouse), dto.WarehouseId.Value);

            foreach (var itemId in itemLineInputs.Select(l => l.ItemId!.Value).Distinct())
            {
                var item = await _context.Items.FirstOrDefaultAsync(i => i.Id == itemId && !i.IsDeleted, ct)
                    ?? throw new NotFoundException(nameof(Item), itemId);
                itemsById[itemId] = item;
            }

            if (_branchAccess is not null) await _branchAccess.EnsureMayUseAsync(warehouse.Id, ct);
            var requestedQuantities = itemLineInputs.GroupBy(l => l.ItemId!.Value).ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));
            foreach (var (itemId, requestedQty) in requestedQuantities)
            {
                var item = itemsById[itemId];
                if (_branchStock is not null) await _branchStock.EnsureAvailableAsync(item, warehouse.Id, requestedQty, ct);
                if (requestedQty > item.QuantityOnHand)
                    throw new ValidationAppException($"الكمية المطلوبة ({requestedQty}) من الصنف {item.Code} أكبر من الرصيد المتاح ({item.QuantityOnHand}).");
            }
        }

        var settings = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct);
        var vatRate = settings?.VatRate ?? 0;

        if (!string.IsNullOrWhiteSpace(dto.CurrencyCode)
            && dto.CurrencyCode.Trim().ToUpperInvariant() != (settings?.DefaultCurrency ?? "EGP")
            && settings is not null && settings.EInvoicingProvider != EInvoicingProvider.None)
        {
            throw new ValidationAppException("لا يمكن حاليًا إصدار فاتورة بعملة مختلفة عن عملة الشركة الأساسية لمنشأة مفعّل عليها الفوترة الإلكترونية.");
        }

        var (currencyCode, exchangeRate) = await _exchangeRateService.ResolveAsync(dto.CurrencyCode, dto.InvoiceDate, ct);

        // Fetched once: this request may add up to two new journal entries (revenue + COGS) before either
        // is saved, so GenerateEntryNumberAsync's DB count can't be re-queried between them without colliding.
        var journalEntrySequenceBase = await _context.JournalEntries.CountAsync(ct);

        var lines = dto.Lines.Select((l, idx) => new SalesInvoiceLine
        {
            LineNumber = idx + 1,
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            LineTotal = Math.Round(l.Quantity * l.UnitPrice, 2),
            ItemId = l.ItemId,
            VatRate = l.VatRate ?? vatRate
        }).ToList();
        if (lines.Any(l => l.VatRate < 0 || l.VatRate > 1)) throw new ValidationAppException("نسبة الضريبة على البند لازم تكون بين 0 و100%.");
        // The electronic invoice (ETA / ZATCA) is built on the company rate for every line, so a line with a different rate cannot go through it yet.
        if (settings is not null && settings.EInvoicingProvider != EInvoicingProvider.None && lines.Any(l => l.VatRate != vatRate))
            throw new ValidationAppException("الفاتورة الإلكترونية (ETA / ZATCA) لسه مش بتدعم بند بنسبة ضريبة مختلفة أو معفي. سجّل كل البنود بنسبة الشركة، أو أوقف الربط.");
        // Tax is worked line by line: a line the company marks as untaxed (0) carries none.
        foreach (var l in lines) l.VatAmount = Math.Round(l.LineTotal * l.VatRate!.Value, 2);

        var subTotal = lines.Sum(l => l.LineTotal);
        // The invoice's tax is worked on each rate's net total (so an invoice at one rate gives exactly what it always did, with no per-line rounding drift).
        var vatAmount = lines.GroupBy(l => l.VatRate!.Value).Sum(g => Math.Round(g.Sum(l => l.LineTotal) * g.Key, 2));
        var totalAmount = subTotal + vatAmount;

        // GL posting and AR always happen in the tenant's functional currency — only the invoice document
        // itself (SubTotal/VatAmount/TotalAmount below) is denominated in the transaction currency.
        var functionalSubTotal = Math.Round(subTotal * exchangeRate, 2);
        var functionalVatAmount = Math.Round(vatAmount * exchangeRate, 2);
        var functionalTotalAmount = functionalSubTotal + functionalVatAmount;

        var salesRevenueAccount = await GetAccountAsync(AccountingConstants.SalesRevenueAccountCode, "إيرادات المبيعات", ct);
        var outputVatAccount = vatAmount > 0 ? await GetAccountAsync(AccountingConstants.OutputVatAccountCode, "ضريبة القيمة المضافة (مخرجات)", ct) : null;

        var journalLines = new List<JournalEntryLine>
        {
            new() { LineNumber = 2, AccountId = salesRevenueAccount.Id, Debit = 0, Credit = functionalSubTotal, Description = "إيرادات مبيعات" }
        };
        if (outputVatAccount is not null)
            journalLines.Add(new JournalEntryLine { LineNumber = 3, AccountId = outputVatAccount.Id, Debit = 0, Credit = functionalVatAmount, Description = "ضريبة مخرجات" });

        if (dto.PaymentTerm == PaymentTerm.Installment)
        {
            if (dto.NumberOfInstallments is null or <= 0)
                throw new ValidationAppException("لازم تحدد عدد الأقساط لفاتورة البيع بالتقسيط.");
            if (dto.FirstInstallmentDueDate is null)
                throw new ValidationAppException("لازم تحدد تاريخ استحقاق القسط الأول.");
        }

        decimal paidAmount;
        if (dto.PaymentTerm is PaymentTerm.Credit or PaymentTerm.Installment)
        {
            var arAccount = await GetAccountAsync(AccountingConstants.AccountsReceivableAccountCode, "العملاء", ct);
            journalLines.Insert(0, new JournalEntryLine { LineNumber = 1, AccountId = arAccount.Id, Debit = functionalTotalAmount, Credit = 0, Description = $"فاتورة مبيعات آجلة - {customer.NameAr}" });
            customer.ArBalance += functionalTotalAmount;
            paidAmount = 0;
        }
        else
        {
            var settlementAccount = await GetSettlementAccountAsync(dto.PaymentTerm, ct);
            journalLines.Insert(0, new JournalEntryLine { LineNumber = 1, AccountId = settlementAccount.Id, Debit = functionalTotalAmount, Credit = 0, Description = $"فاتورة مبيعات - {customer.NameAr}" });
            paidAmount = totalAmount;
        }

        var entry = new JournalEntry
        {
            EntryNumber = $"JV-{(journalEntrySequenceBase + 1):D6}",
            EntryDate = dto.InvoiceDate,
            FiscalPeriodId = dto.FiscalPeriodId,
            Description = $"فاتورة مبيعات - {customer.NameAr}",
            Reference = AccountingConstants.SalesInvoiceReference,
            WarehouseId = warehouse?.Id,
            Status = JournalEntryStatus.Posted,
            Lines = journalLines
        };
        _context.JournalEntries.Add(entry);

        var invoiceNumber = await GenerateInvoiceNumberAsync(ct);

        var invoice = new SalesInvoice
        {
            InvoiceNumber = invoiceNumber,
            InvoiceDate = dto.InvoiceDate,
            CustomerId = customer.Id,
            FiscalPeriodId = dto.FiscalPeriodId,
            WarehouseId = warehouse?.Id,
            CurrencyCode = currencyCode,
            ExchangeRateToFunctional = exchangeRate,
            SubTotal = subTotal,
            VatRate = vatRate,
            VatAmount = vatAmount,
            TotalAmount = totalAmount,
            PaymentTerm = dto.PaymentTerm,
            PaidAmount = paidAmount,
            Notes = dto.Notes,
            JournalEntry = entry,
            Lines = lines
        };

        if (dto.PaymentTerm == PaymentTerm.Installment)
        {
            var count = dto.NumberOfInstallments!.Value;
            var baseAmount = Math.Round(totalAmount / count, 2);
            var installmentLines = new List<SalesInstallmentLine>();
            decimal allocated = 0;
            for (var n = 1; n <= count; n++)
            {
                var amount = n == count ? totalAmount - allocated : baseAmount;
                allocated += amount;
                installmentLines.Add(new SalesInstallmentLine
                {
                    SalesInvoiceId = invoice.Id,
                    InstallmentNumber = n,
                    DueDate = dto.FirstInstallmentDueDate!.Value.AddMonths(n - 1),
                    Amount = amount
                });
            }
            invoice.InstallmentLines = installmentLines;
        }

        _context.SalesInvoices.Add(invoice);

        // Issue stock and post COGS for every line fulfilled from inventory.
        if (itemLineInputs.Count > 0)
        {
            var cogsAccount = await GetAccountAsync(AccountingConstants.CostOfGoodsSoldAccountCode, "تكلفة البضاعة المباعة", ct);
            var inventoryAccount = await GetAccountAsync(AccountingConstants.InventoryAccountCode, "المخزون", ct);

            var movementSequenceBase = await _context.StockMovements.CountAsync(ct);
            decimal totalCogs = 0;
            var stockMovements = new List<StockMovement>();
            foreach (var (itemLine, movementIndex) in itemLineInputs.Select((l, idx) => (l, idx)))
            {
                var item = itemsById[itemLine.ItemId!.Value];
                var unitCost = item.AverageCost;
                var movementCost = Math.Round(itemLine.Quantity * unitCost, 2);
                totalCogs += movementCost;
                item.QuantityOnHand -= itemLine.Quantity;

                stockMovements.Add(new StockMovement
                {
                    MovementNumber = $"SM-{(movementSequenceBase + movementIndex + 1):D6}",
                    MovementDate = dto.InvoiceDate,
                    MovementType = StockMovementType.Issue,
                    ItemId = item.Id,
                    WarehouseId = warehouse!.Id,
                    Quantity = itemLine.Quantity,
                    UnitCost = unitCost,
                    TotalCost = movementCost,
                    Reference = invoiceNumber,
                    Description = $"صرف لفاتورة مبيعات {invoiceNumber}"
                });
            }

            if (totalCogs > 0)
            {
                var cogsEntry = new JournalEntry
                {
                    EntryNumber = $"JV-{(journalEntrySequenceBase + 2):D6}",
                    EntryDate = dto.InvoiceDate,
                    FiscalPeriodId = dto.FiscalPeriodId,
                    Description = $"تكلفة البضاعة المباعة - فاتورة مبيعات {invoiceNumber}",
                    Reference = AccountingConstants.SalesInvoiceReference,
                    WarehouseId = warehouse?.Id,
                    Status = JournalEntryStatus.Posted,
                    Lines =
                    {
                        new JournalEntryLine { LineNumber = 1, AccountId = cogsAccount.Id, Debit = totalCogs, Credit = 0, Description = "تكلفة بضاعة مباعة" },
                        new JournalEntryLine { LineNumber = 2, AccountId = inventoryAccount.Id, Debit = 0, Credit = totalCogs, Description = "صرف من المخزون" }
                    }
                };
                _context.JournalEntries.Add(cogsEntry);
                foreach (var movement in stockMovements)
                    movement.JournalEntry = cogsEntry;
            }

            _context.StockMovements.AddRange(stockMovements);
        }

        await _context.SaveChangesAsync(ct);

        return await GetInvoiceAsync(invoice.Id, ct);
    }

    public async Task<SalesInvoiceDto> RecordPaymentAsync(Guid invoiceId, RecordSalesPaymentDto dto, CancellationToken ct = default)
    {
        if (dto.Amount <= 0)
            throw new ValidationAppException("قيمة الدفعة يجب أن تكون أكبر من صفر.");
        if (dto.Method == PaymentTerm.Credit)
            throw new ValidationAppException("طريقة تحصيل الدفعة لازم تكون كاش أو شبكة.");

        var invoice = await _context.SalesInvoices
            .Include(i => i.Customer)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
            ?? throw new NotFoundException(nameof(SalesInvoice), invoiceId);

        if (invoice.PaymentTerm is not (PaymentTerm.Credit or PaymentTerm.Installment))
            throw new ValidationAppException("الفاتورة دي متحصلة بالكامل عند الإنشاء، مفيش تحصيل إضافي مطلوب.");

        var outstanding = invoice.TotalAmount - invoice.PaidAmount;
        if (dto.Amount > outstanding)
            throw new ValidationAppException($"قيمة الدفعة ({dto.Amount}) أكبر من المبلغ المتبقي ({outstanding}).");

        var period = await _context.FiscalPeriods.FirstOrDefaultAsync(p => p.StartDate <= dto.PaymentDate && p.EndDate >= dto.PaymentDate && !p.IsClosed, ct)
            ?? throw new ValidationAppException("لا توجد فترة محاسبية مفتوحة تغطي تاريخ التحصيل.");

        var settlementAccount = await GetSettlementAccountAsync(dto.Method, ct);
        var arAccount = await GetAccountAsync(AccountingConstants.AccountsReceivableAccountCode, "العملاء", ct);

        // Payment is always collected in the invoice's own currency; the rate on the payment date may
        // differ from the invoice's rate, in which case the gap is a realized FX gain/loss.
        var (_, paymentRate) = await _exchangeRateService.ResolveAsync(invoice.CurrencyCode, dto.PaymentDate, ct);
        var functionalAtInvoiceRate = Math.Round(dto.Amount * invoice.ExchangeRateToFunctional, 2);
        var functionalAtPaymentRate = Math.Round(dto.Amount * paymentRate, 2);
        var fxDifference = functionalAtPaymentRate - functionalAtInvoiceRate;

        var entryLines = new List<JournalEntryLine>
        {
            new() { LineNumber = 1, AccountId = settlementAccount.Id, Debit = functionalAtPaymentRate, Credit = 0, Description = "تحصيل" },
            new() { LineNumber = 2, AccountId = arAccount.Id, Debit = 0, Credit = functionalAtInvoiceRate, Description = "تخفيض رصيد العميل" }
        };
        if (fxDifference > 0)
        {
            var fxGainAccount = await GetAccountAsync(AccountingConstants.FxGainAccountCode, "أرباح فروق العملة", ct);
            entryLines.Add(new JournalEntryLine { LineNumber = 3, AccountId = fxGainAccount.Id, Debit = 0, Credit = fxDifference, Description = "أرباح فروق عملة عند التحصيل" });
        }
        else if (fxDifference < 0)
        {
            var fxLossAccount = await GetAccountAsync(AccountingConstants.FxLossAccountCode, "خسائر فروق العملة", ct);
            entryLines.Add(new JournalEntryLine { LineNumber = 3, AccountId = fxLossAccount.Id, Debit = -fxDifference, Credit = 0, Description = "خسائر فروق عملة عند التحصيل" });
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(ct),
            EntryDate = dto.PaymentDate,
            FiscalPeriodId = period.Id,
            Description = $"تحصيل فاتورة مبيعات {invoice.InvoiceNumber} - {invoice.Customer!.NameAr}",
            Reference = AccountingConstants.SalesInvoiceReference,
            Status = JournalEntryStatus.Posted,
            Lines = entryLines
        };
        _context.JournalEntries.Add(entry);

        invoice.PaidAmount += dto.Amount;
        invoice.Customer!.ArBalance -= functionalAtInvoiceRate;

        _context.SalesPayments.Add(new SalesPayment
        {
            SalesInvoiceId = invoice.Id,
            PaymentDate = dto.PaymentDate,
            Amount = dto.Amount,
            Method = dto.Method,
            Reference = dto.Reference,
            ExchangeRateToFunctional = paymentRate,
            JournalEntry = entry
        });

        await _context.SaveChangesAsync(ct);

        return await GetInvoiceAsync(invoice.Id, ct);
    }

    public async Task<List<CustomerAgingDto>> GetArAgingAsync(DateTime? asOfDate = null, CancellationToken ct = default)
    {
        var referenceDate = (asOfDate ?? DateTime.UtcNow).Date;

        var outstandingInvoices = await _context.SalesInvoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Where(i => (i.PaymentTerm == PaymentTerm.Credit || i.PaymentTerm == PaymentTerm.Installment) && i.TotalAmount > i.PaidAmount)
            .Select(i => new { i.CustomerId, CustomerCode = i.Customer!.Code, CustomerName = i.Customer.NameAr, i.InvoiceDate, Outstanding = i.TotalAmount - i.PaidAmount })
            .ToListAsync(ct);

        var buckets = new Dictionary<Guid, CustomerAgingDto>();
        foreach (var inv in outstandingInvoices)
        {
            if (!buckets.TryGetValue(inv.CustomerId, out var bucket))
            {
                bucket = new CustomerAgingDto { CustomerId = inv.CustomerId, CustomerCode = inv.CustomerCode, CustomerName = inv.CustomerName };
                buckets[inv.CustomerId] = bucket;
            }

            var ageDays = (referenceDate - inv.InvoiceDate.Date).Days;
            bucket.TotalOutstanding += inv.Outstanding;
            if (ageDays <= 30) bucket.Current += inv.Outstanding;
            else if (ageDays <= 60) bucket.Days31To60 += inv.Outstanding;
            else if (ageDays <= 90) bucket.Days61To90 += inv.Outstanding;
            else bucket.Over90Days += inv.Outstanding;
        }

        return buckets.Values.OrderByDescending(b => b.TotalOutstanding).ToList();
    }

    public async Task<List<SalesNoteDto>> GetNotesAsync(CancellationToken ct = default)
    {
        var notes = await _context.SalesNotes
            .AsNoTracking()
            .Include(n => n.Customer)
            .Include(n => n.OriginalInvoice)
            .Include(n => n.Lines)
            .OrderByDescending(n => n.NoteDate)
            .ThenByDescending(n => n.NoteNumber)
            .ToListAsync(ct);

        return notes.Select(Map).ToList();
    }

    public async Task<SalesNoteDto> GetNoteAsync(Guid id, CancellationToken ct = default)
    {
        var note = await LoadNoteAsync(id, ct);
        return Map(note);
    }

    public async Task<byte[]> GetNotePdfAsync(Guid id, CancellationToken ct = default)
    {
        var note = await LoadNoteAsync(id, ct);
        var settings = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(CompanySettings), Guid.Empty);

        var html = SalesNoteHtmlTemplate.Build(note, settings);
        return await _pdfRenderer.RenderAsync(html, ct);
    }

    /// <summary>Credit/Debit note against an existing invoice. v1 always posts through Accounts Receivable
    /// regardless of the original invoice's payment term (Cash/Card/Credit) — a stated simplification, since
    /// refunding a Cash/Card sale in real cash is a separate operational step outside this system for now.
    /// Credit note: decreases what the customer owes (Dr Revenue + Dr Output VAT / Cr AR).
    /// Debit note: increases what the customer owes (Dr AR / Cr Revenue + Cr Output VAT).</summary>
    public async Task<SalesNoteDto> CreateNoteAsync(CreateSalesNoteDto dto, CancellationToken ct = default)
    {
        if (dto.Lines.Count == 0)
            throw new ValidationAppException("لازم يكون في بند واحد على الأقل في الإشعار.");

        foreach (var line in dto.Lines)
        {
            if (line.Quantity <= 0)
                throw new ValidationAppException("الكمية يجب أن تكون أكبر من صفر.");
            if (line.UnitPrice < 0)
                throw new ValidationAppException("سعر الوحدة لا يمكن أن يكون سالبًا.");
        }

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ValidationAppException("سبب الإشعار مطلوب.");

        var originalInvoice = await _context.SalesInvoices
            .Include(i => i.Customer)
            .FirstOrDefaultAsync(i => i.Id == dto.OriginalInvoiceId, ct)
            ?? throw new NotFoundException(nameof(SalesInvoice), dto.OriginalInvoiceId);

        var customer = originalInvoice.Customer!;

        var period = await _context.FiscalPeriods.FirstOrDefaultAsync(p => p.Id == dto.FiscalPeriodId, ct)
            ?? throw new NotFoundException(nameof(FiscalPeriod), dto.FiscalPeriodId);
        if (period.IsClosed)
            throw new ValidationAppException("لا يمكن تسجيل إشعار لفترة محاسبية مقفلة.");

        var vatRate = await GetVatRateAsync(ct);

        var lines = dto.Lines.Select((l, idx) => new SalesNoteLine
        {
            LineNumber = idx + 1,
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            LineTotal = Math.Round(l.Quantity * l.UnitPrice, 2)
        }).ToList();

        var subTotal = lines.Sum(l => l.LineTotal);
        var vatAmount = Math.Round(subTotal * vatRate, 2);
        var totalAmount = subTotal + vatAmount;

        var salesRevenueAccount = await GetAccountAsync(AccountingConstants.SalesRevenueAccountCode, "إيرادات المبيعات", ct);
        var arAccount = await GetAccountAsync(AccountingConstants.AccountsReceivableAccountCode, "العملاء", ct);
        var outputVatAccount = vatAmount > 0 ? await GetAccountAsync(AccountingConstants.OutputVatAccountCode, "ضريبة القيمة المضافة (مخرجات)", ct) : null;

        var isCredit = dto.NoteType == SalesNoteType.Credit;
        var noteNumber = await GenerateNoteNumberAsync(dto.NoteType, ct);
        var description = (isCredit ? "إشعار دائن" : "إشعار مدين") + $" {noteNumber} - {customer.NameAr}";

        var journalLines = new List<JournalEntryLine>();
        if (isCredit)
        {
            journalLines.Add(new JournalEntryLine { LineNumber = 1, AccountId = salesRevenueAccount.Id, Debit = subTotal, Credit = 0, Description = "خصم إيرادات مبيعات" });
            if (outputVatAccount is not null)
                journalLines.Add(new JournalEntryLine { LineNumber = 2, AccountId = outputVatAccount.Id, Debit = vatAmount, Credit = 0, Description = "خصم ضريبة مخرجات" });
            journalLines.Add(new JournalEntryLine { LineNumber = journalLines.Count + 1, AccountId = arAccount.Id, Debit = 0, Credit = totalAmount, Description = "تخفيض رصيد العميل" });
            customer.ArBalance -= totalAmount;
        }
        else
        {
            journalLines.Add(new JournalEntryLine { LineNumber = 1, AccountId = arAccount.Id, Debit = totalAmount, Credit = 0, Description = "زيادة رصيد العميل" });
            journalLines.Add(new JournalEntryLine { LineNumber = 2, AccountId = salesRevenueAccount.Id, Debit = 0, Credit = subTotal, Description = "إيرادات إضافية" });
            if (outputVatAccount is not null)
                journalLines.Add(new JournalEntryLine { LineNumber = 3, AccountId = outputVatAccount.Id, Debit = 0, Credit = vatAmount, Description = "ضريبة مخرجات إضافية" });
            customer.ArBalance += totalAmount;
        }

        var entry = new JournalEntry
        {
            EntryNumber = await GenerateEntryNumberAsync(ct),
            EntryDate = dto.NoteDate,
            FiscalPeriodId = dto.FiscalPeriodId,
            Description = description,
            Reference = isCredit ? AccountingConstants.SalesCreditNoteReference : AccountingConstants.SalesDebitNoteReference,
            Status = JournalEntryStatus.Posted,
            Lines = journalLines
        };
        _context.JournalEntries.Add(entry);

        var note = new SalesNote
        {
            NoteNumber = noteNumber,
            NoteType = dto.NoteType,
            NoteDate = dto.NoteDate,
            OriginalInvoiceId = originalInvoice.Id,
            CustomerId = customer.Id,
            FiscalPeriodId = dto.FiscalPeriodId,
            Reason = dto.Reason,
            SubTotal = subTotal,
            VatRate = vatRate,
            VatAmount = vatAmount,
            TotalAmount = totalAmount,
            Notes = dto.Notes,
            JournalEntry = entry,
            Lines = lines
        };
        _context.SalesNotes.Add(note);

        await _context.SaveChangesAsync(ct);

        return await GetNoteAsync(note.Id, ct);
    }

    private async Task<string> GenerateNoteNumberAsync(SalesNoteType noteType, CancellationToken ct)
    {
        var count = await _context.SalesNotes.CountAsync(n => n.NoteType == noteType, ct);
        var prefix = noteType == SalesNoteType.Credit ? "CN" : "DN";
        return $"{prefix}-{(count + 1):D6}";
    }

    private async Task<SalesNote> LoadNoteAsync(Guid id, CancellationToken ct)
        => await _context.SalesNotes
            .AsNoTracking()
            .Include(n => n.Customer)
            .Include(n => n.OriginalInvoice)
            .Include(n => n.Lines)
            .FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException(nameof(SalesNote), id);

    private static SalesNoteDto Map(SalesNote n) => new()
    {
        Id = n.Id,
        NoteNumber = n.NoteNumber,
        NoteType = n.NoteType,
        NoteDate = n.NoteDate,
        OriginalInvoiceId = n.OriginalInvoiceId,
        OriginalInvoiceNumber = n.OriginalInvoice?.InvoiceNumber ?? string.Empty,
        CustomerId = n.CustomerId,
        CustomerName = n.Customer?.NameAr ?? string.Empty,
        FiscalPeriodId = n.FiscalPeriodId,
        Reason = n.Reason,
        SubTotal = n.SubTotal,
        VatRate = n.VatRate,
        VatAmount = n.VatAmount,
        TotalAmount = n.TotalAmount,
        JournalEntryId = n.JournalEntryId,
        Notes = n.Notes,
        Lines = n.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesNoteLineDto
        {
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.LineTotal
        }).ToList(),
        EInvoiceStatus = n.EInvoiceStatus,
        EInvoiceExternalUuid = n.EInvoiceExternalUuid,
        EInvoiceSubmittedAtUtc = n.EInvoiceSubmittedAtUtc,
        EInvoiceErrorMessage = n.EInvoiceErrorMessage
    };

    private async Task<decimal> GetVatRateAsync(CancellationToken ct)
    {
        var settings = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return settings?.VatRate ?? 0;
    }

    private async Task<Account> GetAccountAsync(string code, string arabicLabel, CancellationToken ct)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.Code == code && !a.IsDeleted, ct)
            ?? throw new ValidationAppException($"حساب {arabicLabel} ({code}) غير موجود في دليل الحسابات.");

    private Task<Account> GetSettlementAccountAsync(PaymentTerm term, CancellationToken ct) => term switch
    {
        PaymentTerm.Cash => GetAccountAsync(AccountingConstants.CashOnHandAccountCode, "الصندوق", ct),
        PaymentTerm.Card => GetAccountAsync(AccountingConstants.BankAccountCode, "البنك", ct),
        _ => throw new ValidationAppException("طريقة دفع غير معروفة.")
    };

    private async Task<string> GenerateEntryNumberAsync(CancellationToken ct)
    {
        var count = await _context.JournalEntries.CountAsync(ct);
        return $"JV-{(count + 1):D6}";
    }

    private async Task<string> GenerateInvoiceNumberAsync(CancellationToken ct)
    {
        var count = await _context.SalesInvoices.CountAsync(ct);
        return $"SI-{(count + 1):D6}";
    }

    private async Task<SalesInvoice> LoadInvoiceAsync(Guid id, CancellationToken ct)
        => await _context.SalesInvoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Warehouse)
            .Include(i => i.Lines).ThenInclude(l => l.Item)
            .Include(i => i.Payments)
            .Include(i => i.InstallmentLines)
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(SalesInvoice), id);

    private static CustomerDto Map(Customer c) => new()
    {
        Id = c.Id,
        Code = c.Code,
        NameAr = c.NameAr,
        NameEn = c.NameEn,
        Phone = c.Phone,
        Email = c.Email,
        TaxRegistrationNumber = c.TaxRegistrationNumber,
        IsActive = c.IsActive,
        ArBalance = c.ArBalance,
        ContactPerson = c.ContactPerson,
        Mobile = c.Mobile,
        Address = c.Address,
        City = c.City,
        CommercialRegisterNumber = c.CommercialRegisterNumber,
        Notes = c.Notes,
        PaymentTermsDays = c.PaymentTermsDays,
        CreditLimit = c.CreditLimit
    };

    /// <summary>A line is "paid" once cumulative payments (invoice.PaidAmount) cover its cumulative schedule
    /// amount through that installment — derived from the one real balance, not a separately-tracked flag.</summary>
    private static List<SalesInstallmentLineDto> MapInstallmentLines(SalesInvoice i)
    {
        decimal cumulative = 0;
        return i.InstallmentLines.OrderBy(l => l.InstallmentNumber).Select(l =>
        {
            cumulative += l.Amount;
            return new SalesInstallmentLineDto
            {
                InstallmentNumber = l.InstallmentNumber,
                DueDate = l.DueDate,
                Amount = l.Amount,
                IsPaid = i.PaidAmount >= cumulative
            };
        }).ToList();
    }

    private static SalesInvoiceDto Map(SalesInvoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        InvoiceDate = i.InvoiceDate,
        CustomerId = i.CustomerId,
        CustomerName = i.Customer?.NameAr ?? string.Empty,
        CurrencyCode = i.CurrencyCode,
        ExchangeRateToFunctional = i.ExchangeRateToFunctional,
        SubTotal = i.SubTotal,
        VatRate = i.VatRate,
        VatAmount = i.VatAmount,
        TotalAmount = i.TotalAmount,
        PaymentTerm = i.PaymentTerm,
        PaidAmount = i.PaidAmount,
        OutstandingAmount = i.TotalAmount - i.PaidAmount,
        JournalEntryId = i.JournalEntryId,
        Notes = i.Notes,
        WarehouseId = i.WarehouseId,
        WarehouseName = i.Warehouse?.NameAr,
        Lines = i.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesInvoiceLineDto
        {
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            ItemId = l.ItemId,
            ItemCode = l.Item?.Code,
            ItemName = l.Item?.NameAr,
            LineTotal = l.LineTotal,
            VatRate = l.VatRate,
            VatAmount = l.VatAmount
        }).ToList(),
        Payments = i.Payments.OrderBy(p => p.PaymentDate).Select(p => new SalesPaymentDto
        {
            Id = p.Id,
            PaymentDate = p.PaymentDate,
            Amount = p.Amount,
            Method = p.Method,
            Reference = p.Reference,
            JournalEntryId = p.JournalEntryId
        }).ToList(),
        InstallmentLines = MapInstallmentLines(i),
        EInvoiceStatus = i.EInvoiceStatus,
        EInvoiceExternalUuid = i.EInvoiceExternalUuid,
        EInvoiceSubmittedAtUtc = i.EInvoiceSubmittedAtUtc,
        EInvoiceErrorMessage = i.EInvoiceErrorMessage
    };
}
