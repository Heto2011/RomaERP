import JsBarcode from "jsbarcode";

export interface LabelItem { name: string; barcode: string; price?: number | null; copies: number }

/** The bars for one code as an SVG string. A valid 13-digit code is drawn as EAN-13, anything else as Code 128, so a shop's own codes print too. */
export function barcodeSvg(code: string): string {
  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  const opts = { width: 2, height: 50, displayValue: true, fontSize: 14, margin: 4 };
  try {
    if (/^\d{13}$/.test(code)) JsBarcode(svg, code, { ...opts, format: "EAN13" });
    else throw new Error("not EAN-13");
  } catch {
    JsBarcode(svg, code, { ...opts, format: "CODE128" });
  }
  return svg.outerHTML;
}

const esc = (s: string) => s.replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c]!);

/** Opens a print sheet of barcode labels (3 per row, one per copy). Returns false if the browser blocked the window. */
export function printBarcodeLabels(items: LabelItem[], rtl: boolean): boolean {
  const cells: string[] = [];
  for (const it of items) {
    const svg = barcodeSvg(it.barcode);
    for (let i = 0; i < Math.max(1, Math.min(200, Math.floor(it.copies))); i++)
      cells.push(`<div class="l"><div class="n">${esc(it.name)}</div>${svg}${it.price ? `<div class="p">${it.price.toLocaleString()}</div>` : ""}</div>`);
  }
  const w = window.open("", "_blank");
  if (!w) return false;
  w.document.write(`<html dir="${rtl ? "rtl" : "ltr"}"><head><meta charset="utf-8"><title>Barcode labels</title><style>
    body{font-family:sans-serif;margin:8mm}.g{display:grid;grid-template-columns:repeat(3,1fr);gap:4mm}
    .l{border:1px dashed #bbb;padding:3mm;text-align:center;break-inside:avoid}.n{font-size:12px;font-weight:600;margin-bottom:2px}.p{font-size:13px;font-weight:700}
    svg{max-width:100%;height:auto}@media print{.l{border:none}}</style></head><body><div class="g">${cells.join("")}</div></body></html>`);
  w.document.close();
  w.print();
  return true;
}
