# Live check report 3 — 2026-12-04

**Company code:** `qa-roma-full-1204c` (Full scope, Saudi Arabia). The test company is throwaway and the owner can delete it from the system console.

## ملخص بالمصري
عملنا شركة تجريبية على الموقع الحي وجربنا كل الفلوز: الباركود، أوامر الصيانة، عرض السعر ← أمر بيع ← فاتورة، أمر الشراء (التعديل مابقاش بيرمي خطأ)، مرتجع ورسوم المشتريات، الفواتير المتكررة، بوابة العميل، تذكرة الدعم (الرد رجّع 200 ورسالتين)، والاشتراك (بيانات التحويل البنكي متظبطة). كله نجح. في الواجهة على الموبايل: مفيش أخطاء كونسول غير طلبين 400 في صفحة `/people` (مرتبطين بحساب الأدمن اللي ملوش سجل موظف)، ومسار `/items` مش موجود — الصحيح `/inventory/items`. الشريط السفلي والـ sheet شغالين في الصفحات التلاتة.

## API flows
| # | Flow | Result | Note |
|---|------|--------|------|
| 1 | Barcode lookup + duplicate | PASS | by-barcode 200; duplicate item → 400 "barcode already used" |
| 2 | Work orders | PASS | create, status InRepair→Ready, Labor+Part lines (total 207), deliver → 200 (status Delivered), sales invoice exists; second order (0 total) deliver-free 200. Initial deliver 400 was only because the part item had 0 stock; passed after stock was received via `/api/purchasing/invoices/receive-inventory`. Deliver-free before Ready → 400 (expected validation). |
| 3 | Quotation → order → invoice | PASS | quotation, accept, order from-quotation, confirm, delivered, convert → all 200 |
| 4 | Purchase order | PASS | create, edit lines twice (3 lines) 200 — no concurrency error; approve, convert to purchase invoice 200 |
| 5 | Purchase notes | PASS | return note 200, additional-charge note 200 |
| 6 | Recurring invoice | PASS | monthly template created; list returns 1 |
| 7 | Customer portal | PASS | link created; `GET /api/portal/me` (X-Company-Code + X-Portal-Token) 200, lists 2 invoices |
| 8 | Support ticket | PASS | create 200; customer reply 200 with 2 messages |
| 9 | Subscription | PASS | `/api/my-subscription` 200; bank-transfer 200, bank details configured: **true** |

Observation (not a failure): converting a purchase order to a purchase invoice with `receiveToWarehouseId` did not raise item stock (stock stayed 0); by design that field is only used for invoices pending approval.

## UI smoke (Chromium 390x800, lang=ar)
| Route | Heading | Console/page errors |
|-------|---------|---------------------|
| / | rendered | none |
| /sales/work-orders | rendered | none |
| /sales/quotations | rendered | none |
| /sales/orders | rendered | none |
| /sales/recurring | rendered | none |
| /purchasing/orders | rendered | none |
| /purchasing/notes | rendered | none |
| /items | **route does not exist** → redirects to `/` | none |
| /inventory/items (actual route) | rendered; 🏷 labels button present and opens the barcode-labels panel | none |
| /people | no h1/h2 found | 2× 400: `GET /api/employee-requests/mine`, `GET /api/employee-requests/my-leave-balance` (admin without employee record) |
| /restaurant-portal | rendered | none |
| /inventory-portal/items | rendered | none |

Bottom nav `.people-bottom-nav` visible on /people, /restaurant-portal, /inventory-portal/items; tapping a tab opens `.people-sheet` on all three (on /restaurant-portal the first tab is a link, the second a button that opens the sheet).

Screenshots are kept in the session scratchpad only. No bugs were fixed in this run.
