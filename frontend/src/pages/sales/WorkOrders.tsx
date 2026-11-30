import { useEffect, useMemo, useState } from "react";
import { WorkOrdersApi, SalesApi, ItemsApi, WarehousesApi, LookupsApi, type WorkOrder, type WorkOrderLine } from "../../api/services";
import type { Customer, FiscalPeriod, Item, Warehouse } from "../../api/types";
import { getErrorMessage } from "../../api/client";
import { useLanguage } from "../../i18n/LanguageContext";
import { bilingualName } from "../../i18n/bilingual";

const TEXT = {
  ar: {
    title: "أوامر الصيانة", add: "استلام جهاز", cancel: "إلغاء", save: "حفظ", customer: "العميل", choose: "اختار...", device: "الجهاز", serial: "الرقم التسلسلي", problem: "العطل (حسب العميل)", diagnosis: "الفحص والإصلاح (من الفني)",
    tech: "الفني", received: "تاريخ الاستلام", expected: "تسليم متوقع", estimate: "تكلفة تقديرية", notes: "ملاحظات", lines: "الأجرة وقطع الغيار", labor: "أجرة", part: "قطعة غيار", desc: "الوصف", qty: "الكمية", price: "السعر", vat: "الضريبة %",
    addLine: "إضافة بند", removeLine: "حذف البند", total: "الإجمالي", number: "الرقم", status: "الحالة", empty: "مفيش أوامر صيانة لسه.", all: "الكل", edit: "فتح / تعديل", timeline: "مراحل الأمر", stockPart: "من المخزون",
    s: { 1: "استُلم", 2: "تحت الإصلاح", 3: "منتظر قطعة", 4: "جاهز للتسليم", 5: "اتسلّم", 6: "ملغي" } as Record<number, string>,
    toRepair: "ابدأ الإصلاح", toWaiting: "منتظر قطعة غيار", toReady: "جاهز للتسليم", reopen: "رجّعه للإصلاح", cancelOrder: "ألغِ الأمر", note: "ملاحظة (اختياري)", printIn: "طباعة إيصال الاستلام",
    deliverTitle: "تسليم الجهاز", invoiceDate: "تاريخ الفاتورة", period: "الفترة المحاسبية", payment: "طريقة الدفع", cash: "نقدي", card: "كارت", credit: "آجل", warehouse: "مخزن قطع الغيار", deliverInvoice: "سلّم وافتح فاتورة", deliverFree: "سلّم من غير فاتورة (ضمان)", close: "إغلاق",
    hint: "الأمر مش بيتسجل في الدفاتر ومش بيخصم قطع غيار. ده بيحصل لما تسلّم الجهاز وتفتح الفاتورة. التسليم بفاتورة للمدير والمحاسب بس.",
    slip: "إيصال استلام جهاز", sign: "توقيع العميل", keep: "احتفظ بهذا الإيصال لاستلام جهازك",
  },
  en: {
    title: "Work orders", add: "Receive a device", cancel: "Cancel", save: "Save", customer: "Customer", choose: "Choose...", device: "Device", serial: "Serial number", problem: "Problem (as the customer says)", diagnosis: "Diagnosis and repair (technician)",
    tech: "Technician", received: "Received on", expected: "Expected back", estimate: "Estimated cost", notes: "Notes", lines: "Labour and parts", labor: "Labour", part: "Spare part", desc: "Description", qty: "Qty", price: "Price", vat: "Tax %",
    addLine: "Add line", removeLine: "Remove line", total: "Total", number: "No.", status: "Status", empty: "No work orders yet.", all: "All", edit: "Open / edit", timeline: "Progress", stockPart: "From stock",
    s: { 1: "Received", 2: "In repair", 3: "Waiting for a part", 4: "Ready for pickup", 5: "Delivered", 6: "Cancelled" } as Record<number, string>,
    toRepair: "Start the repair", toWaiting: "Waiting for a part", toReady: "Ready for pickup", reopen: "Back to repair", cancelOrder: "Cancel the order", note: "Note (optional)", printIn: "Print the receipt",
    deliverTitle: "Hand the device back", invoiceDate: "Invoice date", period: "Fiscal period", payment: "Payment", cash: "Cash", card: "Card", credit: "On account", warehouse: "Spare parts store", deliverInvoice: "Deliver and invoice", deliverFree: "Deliver with no invoice (warranty)", close: "Close",
    hint: "A work order is not booked in the ledger and does not take spare parts out. That happens when you hand the device back and make the invoice. Delivering with an invoice is for the owner and the accountant.",
    slip: "Device receipt", sign: "Customer signature", keep: "Keep this receipt to collect your device",
  },
};
type Line = WorkOrderLine;
const today = () => new Date().toISOString().slice(0, 10);
const blank = (type = 1): Line => ({ lineType: type, description: "", quantity: 1, unitPrice: 0, vatRate: null, itemId: null });
const money = (n: number) => n.toLocaleString(undefined, { maximumFractionDigits: 2 });
const esc = (s: string) => s.replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c]!);

export default function WorkOrders() {
  const { lang } = useLanguage();
  const x = TEXT[lang === "ar" ? "ar" : "en"];
  const [list, setList] = useState<WorkOrder[]>([]);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [items, setItems] = useState<Item[]>([]);
  const [warehouses, setWarehouses] = useState<Warehouse[]>([]);
  const [periods, setPeriods] = useState<FiscalPeriod[]>([]);
  const [vatRate, setVatRate] = useState(0);
  const [error, setError] = useState<string | null>(null);
  const [filter, setFilter] = useState(0);
  const [open, setOpen] = useState<WorkOrder | "new" | null>(null);
  const [f, setF] = useState({ customerId: "", receivedDate: today(), expectedDate: "", deviceName: "", serialNumber: "", problem: "", diagnosis: "", technicianName: "", estimatedCost: "", notes: "" });
  const [lines, setLines] = useState<Line[]>([]);
  const [note, setNote] = useState("");
  const [delivering, setDelivering] = useState(false);
  const [dv, setDv] = useState({ invoiceDate: today(), fiscalPeriodId: "", paymentTerm: 1, warehouseId: "" });

  const load = async () => {
    const [o, c, i, w, p, s] = await Promise.all([WorkOrdersApi.getAll(), SalesApi.getCustomers(), ItemsApi.getAll(), WarehousesApi.getAll(), LookupsApi.fiscalPeriods(), LookupsApi.companySettings()]);
    setList(o.data); setCustomers(c.data); setItems(i.data.filter((k) => k.isActive)); setWarehouses(w.data); setPeriods(p.data.filter((k) => !k.isClosed)); setVatRate(s.data.vatRate);
    return o.data;
  };
  useEffect(() => { load().catch((e) => setError(getErrorMessage(e))); }, []);

  const shown = useMemo(() => list.filter((o) => filter === 0 || o.status === filter), [list, filter]);
  const rate = (l: Line) => l.vatRate ?? vatRate;
  const net = lines.reduce((s, l) => s + l.quantity * l.unitPrice, 0);
  const vat = lines.reduce((s, l) => s + l.quantity * l.unitPrice * rate(l), 0);
  const setLine = (i: number, patch: Partial<Line>) => setLines((p) => p.map((l, k) => (k === i ? { ...l, ...patch } : l)));
  const hasStockPart = lines.some((l) => l.lineType === 2 && l.itemId);

  function show(o: WorkOrder | "new") {
    setError(null); setDelivering(false); setNote("");
    if (o === "new") { setOpen("new"); setF({ customerId: "", receivedDate: today(), expectedDate: "", deviceName: "", serialNumber: "", problem: "", diagnosis: "", technicianName: "", estimatedCost: "", notes: "" }); setLines([]); return; }
    setOpen(o); setF({ customerId: o.customerId, receivedDate: o.receivedDate.slice(0, 10), expectedDate: o.expectedDate?.slice(0, 10) ?? "", deviceName: o.deviceName, serialNumber: o.serialNumber ?? "", problem: o.problem, diagnosis: o.diagnosis ?? "", technicianName: o.technicianName ?? "", estimatedCost: o.estimatedCost != null ? String(o.estimatedCost) : "", notes: o.notes ?? "" });
    setLines(o.lines.map((l) => ({ ...l })));
  }
  const body = () => ({ ...f, expectedDate: f.expectedDate || null, serialNumber: f.serialNumber || null, diagnosis: f.diagnosis || null, technicianName: f.technicianName || null, estimatedCost: f.estimatedCost === "" ? null : Number(f.estimatedCost), notes: f.notes || null, lines });
  async function save(e: React.FormEvent) {
    e.preventDefault(); setError(null);
    try {
      const res = open === "new" ? await WorkOrdersApi.create(body()) : await WorkOrdersApi.update((open as WorkOrder).id, body());
      const all = await load(); setOpen(all.find((o) => o.id === res.data.id) ?? null);
      if (open === "new") show(res.data);
    } catch (err) { setError(getErrorMessage(err)); }
  }
  async function step(status: number) {
    if (open === null || open === "new") return; setError(null);
    try { const r = await WorkOrdersApi.setStatus(open.id, status, note); await load(); show(r.data); } catch (err) { setError(getErrorMessage(err)); }
  }
  async function deliver(free: boolean) {
    if (open === null || open === "new") return; setError(null);
    try {
      const r = free ? await WorkOrdersApi.deliverFree(open.id) : await WorkOrdersApi.deliver(open.id, { invoiceDate: dv.invoiceDate, fiscalPeriodId: dv.fiscalPeriodId, paymentTerm: dv.paymentTerm, warehouseId: dv.warehouseId || null });
      await load(); setDelivering(false); show(r.data);
    } catch (err) { setError(getErrorMessage(err)); }
  }
  function printIn(o: WorkOrder) {
    const w = window.open("", "_blank"); if (!w) return;
    w.document.write(`<html dir="${lang === "ar" ? "rtl" : "ltr"}"><head><meta charset="utf-8"><title>${o.orderNumber}</title><style>body{font-family:sans-serif;padding:24px;max-width:480px}td{padding:4px 8px;vertical-align:top}</style></head><body><h2>${x.slip} ${o.orderNumber}</h2><table><tr><td>${x.customer}</td><td>${esc(o.customerName)}${o.customerPhone ? ` — ${esc(o.customerPhone)}` : ""}</td></tr><tr><td>${x.device}</td><td>${esc(o.deviceName)}</td></tr>${o.serialNumber ? `<tr><td>${x.serial}</td><td>${esc(o.serialNumber)}</td></tr>` : ""}<tr><td>${x.problem}</td><td>${esc(o.problem)}</td></tr><tr><td>${x.received}</td><td>${o.receivedDate.slice(0, 10)}</td></tr>${o.expectedDate ? `<tr><td>${x.expected}</td><td>${o.expectedDate.slice(0, 10)}</td></tr>` : ""}${o.estimatedCost != null ? `<tr><td>${x.estimate}</td><td>${money(o.estimatedCost)}</td></tr>` : ""}</table><p style="margin-top:50px">${x.sign}: ____________________</p><p style="font-size:12px">${x.keep}</p></body></html>`);
    w.document.close(); w.print();
  }

  const cur = open && open !== "new" ? open : null;
  const locked = cur !== null && (cur.status === 5 || cur.status === 6);
  return (
    <div>
      <div className="page-header"><h1>{x.title}</h1><button className="btn" onClick={() => (open ? setOpen(null) : show("new"))}>{open ? x.close : x.add}</button></div>
      <p className="text-muted">{x.hint}</p>
      {error && <div className="alert-error">{error}</div>}

      {open && (
        <form className="card" onSubmit={save} style={{ maxWidth: 860, marginBottom: 16 }}>
          <div className="form-grid">
            <div className="form-field"><label>{x.customer}</label>
              <select required disabled={locked} value={f.customerId} onChange={(e) => setF({ ...f, customerId: e.target.value })}><option value="">{x.choose}</option>{customers.map((c) => <option key={c.id} value={c.id}>{c.nameAr}</option>)}</select></div>
            <div className="form-field"><label>{x.device}</label><input required disabled={locked} maxLength={200} value={f.deviceName} onChange={(e) => setF({ ...f, deviceName: e.target.value })} /></div>
            <div className="form-field"><label>{x.serial}</label><input disabled={locked} maxLength={100} value={f.serialNumber} onChange={(e) => setF({ ...f, serialNumber: e.target.value })} /></div>
            <div className="form-field"><label>{x.received}</label><input type="date" required disabled={locked} value={f.receivedDate} onChange={(e) => setF({ ...f, receivedDate: e.target.value })} /></div>
            <div className="form-field"><label>{x.expected}</label><input type="date" disabled={locked} value={f.expectedDate} onChange={(e) => setF({ ...f, expectedDate: e.target.value })} /></div>
            <div className="form-field"><label>{x.tech}</label><input disabled={locked} maxLength={100} value={f.technicianName} onChange={(e) => setF({ ...f, technicianName: e.target.value })} /></div>
            <div className="form-field"><label>{x.estimate}</label><input type="number" min={0} step="any" disabled={locked} value={f.estimatedCost} onChange={(e) => setF({ ...f, estimatedCost: e.target.value })} /></div>
          </div>
          <div className="form-field"><label>{x.problem}</label><textarea rows={2} required disabled={locked} maxLength={1000} value={f.problem} onChange={(e) => setF({ ...f, problem: e.target.value })} /></div>
          <div className="form-field"><label>{x.diagnosis}</label><textarea rows={2} disabled={locked} maxLength={2000} value={f.diagnosis} onChange={(e) => setF({ ...f, diagnosis: e.target.value })} /></div>
          <label>{x.lines}</label>
          {lines.map((l, i) => (
            <div key={i} style={{ display: "grid", gridTemplateColumns: "1fr 1.6fr 2fr .8fr 1fr .8fr auto", gap: 6, marginBottom: 6 }}>
              <select disabled={locked} value={l.lineType} onChange={(e) => setLine(i, { lineType: Number(e.target.value), itemId: null })}><option value={1}>{x.labor}</option><option value={2}>{x.part}</option></select>
              {l.lineType === 2 ? (
                <select disabled={locked} value={l.itemId ?? ""} onChange={(e) => { const it = items.find((k) => k.id === e.target.value); setLine(i, { itemId: e.target.value || null, description: it ? bilingualName(it.nameAr, it.nameEn, lang) : l.description }); }}>
                  <option value="">{x.stockPart}...</option>{items.map((it) => <option key={it.id} value={it.id}>{it.code} - {bilingualName(it.nameAr, it.nameEn, lang)} ({it.quantityOnHand})</option>)}
                </select>
              ) : <span />}
              <input required disabled={locked} value={l.description} placeholder={x.desc} onChange={(e) => setLine(i, { description: e.target.value })} />
              <input type="number" min={0} step="any" disabled={locked} value={l.quantity} onChange={(e) => setLine(i, { quantity: Number(e.target.value) })} />
              <input type="number" min={0} step="any" disabled={locked} value={l.unitPrice} onChange={(e) => setLine(i, { unitPrice: Number(e.target.value) })} />
              <input type="number" min={0} max={100} step="any" disabled={locked} value={l.vatRate === null ? vatRate * 100 : l.vatRate * 100} onChange={(e) => setLine(i, { vatRate: Number(e.target.value) / 100 })} />
              <button type="button" className="btn btn-secondary btn-sm" disabled={locked} title={x.removeLine} onClick={() => setLines((p) => p.filter((_, k) => k !== i))}>×</button>
            </div>
          ))}
          {!locked && <div style={{ display: "flex", gap: 6 }}><button type="button" className="btn btn-secondary btn-sm" onClick={() => setLines((p) => [...p, blank(1)])}>+ {x.labor}</button><button type="button" className="btn btn-secondary btn-sm" onClick={() => setLines((p) => [...p, blank(2)])}>+ {x.part}</button></div>}
          <div className="form-field" style={{ marginTop: 10 }}><label>{x.notes}</label><input disabled={locked} maxLength={1000} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></div>
          <div>{money(net)} + {money(vat)} = <strong>{x.total}: {money(net + vat)}</strong></div>
          {!locked && <button className="btn" style={{ marginTop: 10 }}>{x.save}</button>}

          {cur && (
            <div style={{ marginTop: 14, borderTop: "1px solid var(--color-border)", paddingTop: 10 }}>
              <strong>{x.status}: {x.s[cur.status]}</strong>
              {!locked && <div className="form-field" style={{ marginTop: 6 }}><label>{x.note}</label><input maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} /></div>}
              {!locked && (
                <div style={{ display: "flex", gap: 6, flexWrap: "wrap", marginTop: 6 }}>
                  {cur.status === 1 && <button type="button" className="btn btn-secondary btn-sm" onClick={() => step(2)}>{x.toRepair}</button>}
                  {cur.status === 2 && <button type="button" className="btn btn-secondary btn-sm" onClick={() => step(3)}>{x.toWaiting}</button>}
                  {cur.status === 2 && <button type="button" className="btn btn-sm" onClick={() => step(4)}>{x.toReady}</button>}
                  {(cur.status === 3 || cur.status === 4) && <button type="button" className="btn btn-secondary btn-sm" onClick={() => step(2)}>{x.reopen}</button>}
                  {cur.status === 4 && <button type="button" className="btn btn-sm" onClick={() => setDelivering((d) => !d)}>{x.deliverTitle}</button>}
                  <button type="button" className="btn btn-secondary btn-sm" onClick={() => step(6)}>{x.cancelOrder}</button>
                </div>
              )}
              {delivering && cur.status === 4 && (
                <div className="card" style={{ marginTop: 8 }}>
                  <div className="form-grid">
                    <div className="form-field"><label>{x.invoiceDate}</label><input type="date" value={dv.invoiceDate} onChange={(e) => setDv({ ...dv, invoiceDate: e.target.value })} /></div>
                    <div className="form-field"><label>{x.period}</label><select value={dv.fiscalPeriodId} onChange={(e) => setDv({ ...dv, fiscalPeriodId: e.target.value })}><option value="">{x.choose}</option>{periods.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></div>
                    <div className="form-field"><label>{x.payment}</label><select value={dv.paymentTerm} onChange={(e) => setDv({ ...dv, paymentTerm: Number(e.target.value) })}><option value={1}>{x.cash}</option><option value={2}>{x.card}</option><option value={3}>{x.credit}</option></select></div>
                    {hasStockPart && <div className="form-field"><label>{x.warehouse}</label><select value={dv.warehouseId} onChange={(e) => setDv({ ...dv, warehouseId: e.target.value })}><option value="">{x.choose}</option>{warehouses.map((w) => <option key={w.id} value={w.id}>{w.nameAr}</option>)}</select></div>}
                  </div>
                  <div style={{ display: "flex", gap: 8, marginTop: 8, flexWrap: "wrap" }}>
                    <button type="button" className="btn" disabled={!dv.fiscalPeriodId || (hasStockPart && !dv.warehouseId)} onClick={() => deliver(false)}>{x.deliverInvoice}</button>
                    {cur.totalAmount === 0 && <button type="button" className="btn btn-secondary" onClick={() => deliver(true)}>{x.deliverFree}</button>}
                  </div>
                </div>
              )}
              <div style={{ marginTop: 10 }}>
                <strong>{x.timeline}</strong>
                {cur.events.map((ev, k) => <div key={k} className="text-muted" style={{ fontSize: 13 }}>{ev.atUtc.slice(0, 16).replace("T", " ")} — {x.s[ev.status]}{ev.note ? ` — ${ev.note}` : ""}{ev.byName ? ` (${ev.byName})` : ""}</div>)}
              </div>
              <button type="button" className="btn btn-secondary btn-sm" style={{ marginTop: 8 }} onClick={() => printIn(cur)}>{x.printIn}</button>
            </div>
          )}
        </form>
      )}

      <div className="card" style={{ overflowX: "auto" }}>
        <div style={{ display: "flex", gap: 6, flexWrap: "wrap", marginBottom: 8 }}>
          {[0, 1, 2, 3, 4, 5, 6].map((s) => <button key={s} className={"btn btn-sm" + (filter === s ? "" : " btn-secondary")} onClick={() => setFilter(s)}>{s === 0 ? x.all : x.s[s]}</button>)}
        </div>
        {shown.length === 0 ? <p className="text-muted">{x.empty}</p> : (
          <table>
            <thead><tr><th>{x.number}</th><th>{x.customer}</th><th>{x.device}</th><th>{x.received}</th><th>{x.total}</th><th>{x.status}</th><th /></tr></thead>
            <tbody>{shown.map((o) => (
              <tr key={o.id}><td>{o.orderNumber}</td><td>{o.customerName}</td><td>{o.deviceName}</td><td>{o.receivedDate.slice(0, 10)}</td><td>{money(o.totalAmount)}</td><td>{x.s[o.status]}</td>
                <td><button className="btn btn-secondary btn-sm" onClick={() => show(o)}>{x.edit}</button></td></tr>
            ))}</tbody>
          </table>
        )}
      </div>
    </div>
  );
}
