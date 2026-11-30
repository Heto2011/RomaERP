import { useMemo, useState } from "react";
import type { Item } from "../api/types";
import { printBarcodeLabels } from "../utils/barcodeLabels";
import { useLanguage } from "../i18n/LanguageContext";
import { bilingualName } from "../i18n/bilingual";

/** Pick the items that have a barcode, say how many labels of each, and print a sheet to stick on the products. */
export default function BarcodeLabelsPanel({ items, onClose }: { items: Item[]; onClose: () => void }) {
  const { lang } = useLanguage();
  const ar = lang === "ar";
  const withCode = useMemo(() => items.filter((i) => i.isActive && (i.barcode ?? "").trim() !== ""), [items]);
  const [copies, setCopies] = useState<Record<string, number>>({});
  const [error, setError] = useState<string | null>(null);
  const total = withCode.reduce((s, i) => s + (copies[i.id] ?? 0), 0);

  function print() {
    setError(null);
    try {
      const chosen = withCode.filter((i) => (copies[i.id] ?? 0) > 0).map((i) => ({ name: bilingualName(i.nameAr, i.nameEn, lang), barcode: i.barcode!.trim(), price: i.isMenuItem && i.menuPrice > 0 ? i.menuPrice : null, copies: copies[i.id] }));
      if (chosen.length === 0) { setError(ar ? "اختار صنف واحد على الأقل وعدد الملصقات." : "Choose at least one item and a number of labels."); return; }
      if (!printBarcodeLabels(chosen, ar)) setError(ar ? "المتصفح منع نافذة الطباعة. اسمح بالنوافذ المنبثقة." : "The browser blocked the print window. Allow pop-ups.");
    } catch { setError(ar ? "في باركود مش مقبول للطباعة. راجع الأكواد (حروف وأرقام إنجليزي بس)." : "A barcode cannot be printed. Check the codes (English letters and digits only)."); }
  }

  return (
    <div className="card" style={{ maxWidth: 720, marginBottom: 16 }}>
      <div style={{ display: "flex", justifyContent: "space-between", gap: 8 }}>
        <strong>{ar ? "طباعة ملصقات الباركود" : "Print barcode labels"}</strong>
        <button className="btn btn-secondary btn-sm" onClick={onClose}>{ar ? "إغلاق" : "Close"}</button>
      </div>
      <p className="text-muted" style={{ margin: "6px 0" }}>{ar ? "اكتب عدد الملصقات لكل صنف. اللي ليه باركود بس هو اللي بيظهر هنا. الكود المكوّن من 13 رقم صحيح بيتطبع EAN-13، وغيره Code 128." : "Enter how many labels for each item. Only items with a barcode are listed. A valid 13-digit code prints as EAN-13, anything else as Code 128."}</p>
      {error && <div className="alert-error">{error}</div>}
      {withCode.length === 0 ? <p className="text-muted">{ar ? "مفيش أصناف ليها باركود لسه. اكتب الباركود في الصنف الأول." : "No item has a barcode yet. Add a barcode to an item first."}</p> : (
        <div style={{ maxHeight: 320, overflowY: "auto" }}>
          {withCode.map((i) => (
            <div key={i.id} style={{ display: "flex", gap: 8, alignItems: "center", padding: "4px 0", borderTop: "1px solid var(--color-border)" }}>
              <span style={{ flex: 1 }}>{bilingualName(i.nameAr, i.nameEn, lang)} <span className="text-muted" style={{ direction: "ltr", display: "inline-block" }}>{i.barcode}</span></span>
              <input type="number" min={0} max={200} value={copies[i.id] ?? 0} style={{ width: 80 }} onChange={(e) => setCopies({ ...copies, [i.id]: Math.max(0, Math.min(200, Number(e.target.value) || 0)) })} />
            </div>
          ))}
        </div>
      )}
      <div style={{ display: "flex", gap: 8, marginTop: 10, alignItems: "center" }}>
        <button className="btn" onClick={print} disabled={withCode.length === 0}>{ar ? `اطبع (${total} ملصق)` : `Print (${total} labels)`}</button>
        {withCode.length > 0 && <button className="btn btn-secondary btn-sm" onClick={() => setCopies(Object.fromEntries(withCode.map((i) => [i.id, 1])))}>{ar ? "ملصق واحد لكل صنف" : "One label each"}</button>}
      </div>
    </div>
  );
}
