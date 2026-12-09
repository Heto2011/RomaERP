import { useEffect, useRef, useState } from "react";
import { ItemsApi, PurchasingApi, WarehousesApi } from "../../api/services";
import {
  type InventoryReceipt,
  type Item,
  type ReceiveInventoryPurchaseLineInput,
  type Vendor,
  type Warehouse,
} from "../../api/types";
import { getErrorMessage } from "../../api/client";
import { useLanguage } from "../../i18n/LanguageContext";
import { bilingualName } from "../../i18n/bilingual";
import { makeSequentialCodeGenerator } from "../../utils/sequentialCode";

const emptyLine = (): ReceiveInventoryPurchaseLineInput => ({ itemId: "", quantity: 1, unitCost: 0, lotNumber: "", expiryDate: "" });

export default function PurchaseReceivingPage() {
  const { t, lang } = useLanguage();
  const [vendors, setVendors] = useState<Vendor[]>([]);
  const [warehouses, setWarehouses] = useState<Warehouse[]>([]);
  const [items, setItems] = useState<Item[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [lastReceipt, setLastReceipt] = useState<InventoryReceipt | null>(null);

  const [vendorId, setVendorId] = useState("");
  const [warehouseId, setWarehouseId] = useState("");
  const [receiptDate, setReceiptDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [notes, setNotes] = useState("");
  const [lines, setLines] = useState<ReceiveInventoryPurchaseLineInput[]>([emptyLine()]);

  const [showNewVendor, setShowNewVendor] = useState(false);
  const orNull = (v?: string) => (v && v.trim() ? v.trim() : null);
  const [newVendorName, setNewVendorName] = useState("");
  const [nv, setNv] = useState<Record<string, string>>({});
  const setNvField = (k: string, v: string) => setNv((f) => ({ ...f, [k]: v }));
  const [newVendorError, setNewVendorError] = useState<string | null>(null);
  const [savingVendor, setSavingVendor] = useState(false);
  const vendorCodeGenRef = useRef<() => string>(() => "");

  const netTotal = lines.reduce((sum, l) => sum + l.quantity * l.unitCost, 0);

  async function load() {
    const [vendRes, whRes, itemsRes] = await Promise.all([
      PurchasingApi.getVendors(),
      WarehousesApi.getAll(),
      ItemsApi.getAll(),
    ]);
    setVendors(vendRes.data);
    setWarehouses(whRes.data);
    setItems(itemsRes.data);
  }

  useEffect(() => {
    load();
  }, []);

  useEffect(() => {
    if (!warehouseId && warehouses.length > 0) setWarehouseId(warehouses[0].id);
  }, [warehouses, warehouseId]);

  function updateLine(idx: number, patch: Partial<ReceiveInventoryPurchaseLineInput>) {
    setLines((prev) => prev.map((l, i) => (i === idx ? { ...l, ...patch } : l)));
  }

  function addLine() {
    setLines((prev) => [...prev, emptyLine()]);
  }

  function removeLine(idx: number) {
    setLines((prev) => (prev.length > 1 ? prev.filter((_, i) => i !== idx) : prev));
  }

  function openNewVendor() {
    vendorCodeGenRef.current = makeSequentialCodeGenerator(vendors.map((v) => v.code));
    setNewVendorName("");
    setNv({});
    setNewVendorError(null);
    setShowNewVendor(true);
  }

  async function handleCreateVendor(e: React.FormEvent) {
    e.preventDefault();
    setNewVendorError(null);
    setSavingVendor(true);
    try {
      const res = await PurchasingApi.createVendor({
        code: vendorCodeGenRef.current(),
        nameAr: newVendorName,
        nameEn: (nv.nameEn ?? "").trim() || newVendorName,
        phone: orNull(nv.phone),
        email: orNull(nv.email),
        taxRegistrationNumber: orNull(nv.tax),
        contactPerson: orNull(nv.contactPerson),
        mobile: orNull(nv.mobile),
        address: orNull(nv.address),
        city: orNull(nv.city),
        commercialRegisterNumber: orNull(nv.commercialRegister),
        paymentTermsDays: Number(nv.paymentTermsDays) || 0,
        bankName: orNull(nv.bankName),
        bankAccountNumber: orNull(nv.bankAccount),
        notes: orNull(nv.notes),
      });
      setVendors((prev) => [...prev, res.data]);
      setVendorId(res.data.id);
      setShowNewVendor(false);
    } catch (err) {
      setNewVendorError(getErrorMessage(err));
    } finally {
      setSavingVendor(false);
    }
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const res = await PurchasingApi.receiveInventoryPurchase({
        vendorId,
        receiptDate,
        warehouseId,
        notes: notes || null,
        lines: lines.filter((l) => l.itemId).map((l) => ({ ...l, lotNumber: l.lotNumber || null, expiryDate: l.expiryDate || null })),
      });
      setLastReceipt(res.data);
      setLines([emptyLine()]);
      setNotes("");
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>{t.restaurant.purchaseReceivingTitle}</h1>
      </div>
      <p className="text-muted">{t.restaurant.purchaseReceivingIntro}</p>

      {error && <div className="alert-error">{error}</div>}

      {lastReceipt && (
        <div className="card" style={{ marginBottom: 16, borderInlineStart: "4px solid var(--color-success)" }}>
          <strong>{t.restaurant.receiptSaved} — {lastReceipt.vendorName}</strong>
          <table style={{ marginTop: 10 }}>
            <thead>
              <tr>
                <th>{t.inventory.itemsTitle}</th>
                <th>{t.common.quantity}</th>
                <th>{t.restaurant.unitCostExVat}</th>
                <th>{t.inventory.quantityOnHand}</th>
                <th>{t.inventory.averageCost}</th>
              </tr>
            </thead>
            <tbody>
              {lastReceipt.lines.map((l) => (
                <tr key={l.itemId}>
                  <td>{l.itemCode} - {l.itemName}</td>
                  <td>{l.quantity.toLocaleString()}</td>
                  <td>{l.unitCost.toLocaleString()}</td>
                  <td>{l.newQuantityOnHand.toLocaleString()}</td>
                  <td>{l.newAverageCost.toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="card">
        <form onSubmit={handleSubmit}>
          <div className="form-grid">
            <div className="form-field">
              <label>{t.purchasing.vendor}</label>
              <div style={{ display: "flex", gap: 8 }}>
                <select value={vendorId} onChange={(e) => setVendorId(e.target.value)} required style={{ flex: 1 }}>
                  <option value="" disabled>-</option>
                  {vendors.map((v) => (
                    <option key={v.id} value={v.id}>{v.code} - {bilingualName(v.nameAr, v.nameEn, lang)}</option>
                  ))}
                </select>
                <button type="button" className="btn btn-secondary btn-sm" onClick={openNewVendor}>
                  + {t.purchasing.newVendor}
                </button>
              </div>
            </div>
            <div className="form-field">
              <label>{t.common.date}</label>
              <input type="date" value={receiptDate} onChange={(e) => setReceiptDate(e.target.value)} required />
            </div>
            <div className="form-field">
              <label>{t.sales.warehouse}</label>
              <select value={warehouseId} onChange={(e) => setWarehouseId(e.target.value)} required>
                <option value="" disabled>-</option>
                {warehouses.map((w) => (
                  <option key={w.id} value={w.id}>{w.code} - {bilingualName(w.nameAr, w.nameEn, lang)}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label>{t.common.notes}</label>
              <input value={notes} onChange={(e) => setNotes(e.target.value)} />
            </div>
          </div>

          <table style={{ marginTop: 16 }}>
            <thead>
              <tr>
                <th>{t.inventory.itemsTitle}</th>
                <th>{t.common.quantity}</th>
                <th>{t.restaurant.unitCostExVat}</th>
                <th>{t.inventory.lotNumber}</th>
                <th>{t.inventory.expiryDate}</th>
                <th>{t.common.total}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {lines.map((line, idx) => {
                const selectedItem = items.find((i) => i.id === line.itemId);
                const isLotTracked = selectedItem?.isLotTracked ?? false;
                return (
                  <tr key={idx}>
                    <td>
                      <select value={line.itemId} onChange={(e) => updateLine(idx, { itemId: e.target.value })} required>
                        <option value="" disabled>-</option>
                        {items.map((i) => (
                          <option key={i.id} value={i.id}>{i.code} - {bilingualName(i.nameAr, i.nameEn, lang)}</option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <input type="number" min={0.001} step="0.001" style={{ width: 100 }} value={line.quantity}
                        onChange={(e) => updateLine(idx, { quantity: Number(e.target.value) })} required />
                    </td>
                    <td>
                      <input type="number" min={0} step="0.01" style={{ width: 120 }} value={line.unitCost}
                        onChange={(e) => updateLine(idx, { unitCost: Number(e.target.value) })} required />
                    </td>
                    <td>
                      <input value={line.lotNumber ?? ""} disabled={!isLotTracked} required={isLotTracked} style={{ width: 110 }}
                        onChange={(e) => updateLine(idx, { lotNumber: e.target.value })} />
                    </td>
                    <td>
                      <input type="date" value={line.expiryDate ?? ""} disabled={!isLotTracked} required={isLotTracked}
                        onChange={(e) => updateLine(idx, { expiryDate: e.target.value })} />
                    </td>
                    <td>{(line.quantity * line.unitCost).toLocaleString()}</td>
                    <td>
                      <button type="button" className="btn btn-secondary btn-sm" onClick={() => removeLine(idx)}>{t.common.delete}</button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
          <button type="button" className="btn btn-secondary btn-sm" style={{ marginTop: 10 }} onClick={addLine}>
            + {t.common.add}
          </button>

          <div className="card" style={{ marginTop: 16, maxWidth: 320, marginInlineStart: "auto" }}>
            <div style={{ display: "flex", justifyContent: "space-between", fontWeight: 700 }}><span>{t.common.total}</span><span>{netTotal.toLocaleString()}</span></div>
          </div>

          <button className="btn" type="submit" disabled={loading} style={{ marginTop: 16 }}>
            {loading ? t.common.loading : t.restaurant.saveReceipt}
          </button>
        </form>
      </div>

      {showNewVendor && (
        <div className="modal-overlay" onClick={() => setShowNewVendor(false)}>
          <div className="card" style={{ maxWidth: 420, margin: "5% auto", maxHeight: "90vh", overflowY: "auto" }} onClick={(e) => e.stopPropagation()}>
            <h3 style={{ marginTop: 0 }}>{t.purchasing.newVendor}</h3>
            {newVendorError && <div className="alert-error">{newVendorError}</div>}
            <form onSubmit={handleCreateVendor}>
              <div className="form-field">
                <label>{t.common.nameAr}</label>
                <input value={newVendorName} onChange={(e) => setNewVendorName(e.target.value)} required autoFocus />
              </div>
              <div className="form-field">
                <label>{t.common.nameEn}</label>
                <input value={nv.nameEn ?? ""} onChange={(e) => setNvField("nameEn", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyCommercialRegister}</label>
                <input value={nv.commercialRegister ?? ""} onChange={(e) => setNvField("commercialRegister", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.common.taxNumber}</label>
                <input value={nv.tax ?? ""} onChange={(e) => setNvField("tax", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyContactPerson}</label>
                <input value={nv.contactPerson ?? ""} onChange={(e) => setNvField("contactPerson", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.common.phone}</label>
                <input value={nv.phone ?? ""} onChange={(e) => setNvField("phone", e.target.value)} inputMode="tel" />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyMobile}</label>
                <input value={nv.mobile ?? ""} onChange={(e) => setNvField("mobile", e.target.value)} inputMode="tel" />
              </div>
              <div className="form-field">
                <label>{t.common.email}</label>
                <input value={nv.email ?? ""} onChange={(e) => setNvField("email", e.target.value)} type="email" />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyAddress}</label>
                <input value={nv.address ?? ""} onChange={(e) => setNvField("address", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyCity}</label>
                <input value={nv.city ?? ""} onChange={(e) => setNvField("city", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyPaymentTermsDays}</label>
                <input value={nv.paymentTermsDays ?? ""} onChange={(e) => setNvField("paymentTermsDays", e.target.value)} type="number" min={0} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyBankName}</label>
                <input value={nv.bankName ?? ""} onChange={(e) => setNvField("bankName", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.purchasing.partyBankAccount}</label>
                <input value={nv.bankAccount ?? ""} onChange={(e) => setNvField("bankAccount", e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.common.notes}</label>
                <input value={nv.notes ?? ""} onChange={(e) => setNvField("notes", e.target.value)} />
              </div>
              <div style={{ display: "flex", gap: 8, marginTop: 14 }}>
                <button className="btn" type="submit" disabled={savingVendor}>
                  {savingVendor ? t.common.loading : t.common.save}
                </button>
                <button className="btn btn-secondary" type="button" onClick={() => setShowNewVendor(false)}>
                  {t.common.cancel}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
