# Live screenshots — 2026-12-21 (romagroup.app, test companies)

Test data was added by API (only inside the four test companies; nothing deleted). Companies R1 (POS Egypt), R2 (HR Saudi), R3 (Full ERP Egypt), R4 (Accounting Saudi). In-app screens use the **Arabic UI**, desktop 1366x850 @2x unless "phone" (390x844).

## Files
| File | Shows |
|---|---|
| 01-home-6-cards.png | Public home (roma-group.html), desktop, 6 product cards |
| 02-home-6-cards-phone.png | Same, 390x844 phone |
| 03-roma-pos-page.png | Roma POS marketing page, Arabic, full page |
| 04-roma-hr-page.png | Roma HR marketing page, Arabic, full page |
| 05-roma-accounting-page.png | Roma Accounting marketing page, Arabic, full page |
| 06-pricing-page-qr.png | roma-erp.html from prices (#tiers) down to the QR block |
| 06a-pricing-tiers.png / 06b-qr-section.png | Extra crops: prices only / QR block only |
| 07-r1-pos-screen-desktop.png | R1 cashier POS, shift open, table 5 order selected, menu tabs + dishes |
| 08-r1-pos-screen-phone.png | Same on phone |
| 09-r1-kitchen-display.png | R1 kitchen screen with 2 open orders |
| 10-r1-tables.png | R1 tables: 6 tables, 2 busy |
| 18-r1-my-subscription.png | R1 My subscription page |
| 20-r1-home-upgrade-card.png | R1 home with the upgrade card |
| 24-r1-purchase-receiving-vendor-dialog.png | R1 purchase receiving with the "New vendor" dialog open (not saved) |
| 11-r3-invoice-pdf-page1.png | R3 sales invoice SI-000009 PDF, page 1 |
| 12-r3-invoice-pdf-phone-width.png | Same page rendered 390px wide |
| 14-r3-dashboard-desktop.png / 15-r3-dashboard-phone.png | R3 home dashboard |
| 16-r3-sales-invoices-list.png | R3 sales invoices list |
| 17-r3-fiscal-years.png | R3 fiscal years 2027 and 2026 |
| 27-dark-mode-r3-dashboard.png | R3 dashboard in dark mode |
| 13-r2-payslip-pdf-ar.png | R2 Arabic payslip PDF (Noura Al-Dosari), page 1 |
| 19-r2-my-subscription.png | R2 My subscription |
| 21-r2-people-home-desktop.png / 22-r2-people-home-phone.png | R2 People home, desktop / phone with bottom bar |
| 23-r2-payroll.png | R2 payroll runs (December 2026 approved) |
| 23b-r2-employees.png | Extra: R2 employee list |
| 25-r4-users.png | R4 users page |
| 26-r4-balance-sheet.png | R4 balance sheet after 3 customers and 4 invoices |

## Not done / limits
- **Company rename ("مطعم الورد", "شركة النور للتجارة", "شركة الأفق للخدمات"), Cairo address, tax number, phone: NOT possible.** There is no company-settings page or customer-facing API to change them (only /system, which was off limits). So screens and PDFs still show the signup names ("لايف تست r2/r3").
- R1/R3 data had mostly been created already by the earlier attempt (menu of 16 items, 12 orders, 7 customers, invoices); I only added shift, extra R3 invoices, and all R2 and R4 data.
- Only 1 attendance record (see below).

## Things that look wrong, broken, cut off or ugly
- Company rename/address/tax number: NO tenant-facing way exists (no settings page or endpoint; only /system, which was off-limits). R1/R3/R2 keep their signup names; PDFs show no Cairo address/tax number. Product gap.
- R1 POS phone (08): the 3 panels do not fit in 390px; order list is squeezed on the right, the menu grid is cut off at the edge and the ticket is clipped (cut off).
- R1 menu: two leftover English category tabs ("Burgers", "Drinks") next to the Arabic ones, from earlier test items (mixed language).
- R1 vendor dialog (24): button reads "+ + مورد جديد" (double plus); dialog fields stacked with labels tight above inputs.
- R1 POS desktop (07): order ticket's line names are truncated ("ساندوتش ...").
- R3 data: 7 customers (incl. leftover "عميل اختبار"), 6 vendors, 10 items, 13 sales invoices (cash, credit, part-paid), 9 purchase invoices. I added 4 larger sales invoices (SI-000011..14) because purchases (~190k) were far above sales and the dashboard showed negative profit.
- R3 dashboard (14/15/27): "السيولة المتاحة" (cash available) is still NEGATIVE (-83,374) — no opening capital/cash was entered, purchases paid in cash. Looks alarming to a customer. Also the "6-month sales" chart is empty for Jul–Oct except one thin bar.
- R3 invoice PDF (11/12): header shows the signup name "لايف تست r3 / LiveTest R3 2026-12-21" (no Cairo address, phone or tax number because there is no way to set them); Arabic text renders correctly; the totals block (الصافي/الضريبة/الإجمالي) sits on the LEFT while the rest of the page is right-to-left (direction mismatch). Footer text in Arabic fine. Customer box shows only the name (no address/tax no.).
- R3 phone dashboard (15): everything shrinks into a single narrow column; tiny text in the full-page screenshot, top menu wraps into several rows.
- R3 invoices list (16): 8 action buttons per row; very wide table; "الفاتورة الإلكترونية" column shows "لم تُرسل" on every row (even for Egyptian co. with no e-invoicing set up).
- R3 fiscal years (17): 2027 and 2026 both present, all 12 periods open. 2027 listed first.
- R2 data: departments المبيعات/المحاسبة/التشغيل, 5 positions, 6 employees (EMP-101..106, 4,000–12,000 SAR). Creating an employee with nationality "Saudi" (free text instead of ISO code "SA") returns HTTP 500 "unexpected error" instead of a clear 400 (API problem). EMP-101 was first created with wrong data and corrected via PUT.
- R2 attendance: check-in only works for the logged-in user's own employee record and needs GPS (+face photo if set), so only ONE attendance record (admin, outside the geofence) exists — not "a few".
- R2 leave: both leave requests were filed by the admin's own employee "Live Tester" (the API only creates for yourself): one annual (28–31 Dec, pending, shows on home "needs your approval") and one sick leave (approved). Names in the people home show the English name "Live Tester" in the Arabic UI.
- R2 payroll (23): December 2026 run, 8 employees, total net 46,417.5, approved. An earlier "Dec 2026 live test" run (2 employees) also exists for the same month, so the list shows two December runs (confusing). Net salary of the 12,000 employee is 10,830 (GOSI 9%), amounts shown like "46,417.5" / "5,415" without a currency symbol.
- R2 payslip PDF (13): Arabic renders and reads right-to-left correctly; page is mostly empty (payslip occupies top third). Header shows the signup name "لايف تست r2 / LiveTest R2 2026-12-21". The date line "تاريخ الدفع: 21-12-2026" is formatted as day-month-year with Latin digits while the rest is Arabic text.
- R2 home (21/22): upgrade card shows list price struck through directly beside the price ("14999" / "249199") — the strike-through and the real price visually merge into one number. On the phone (22) the bottom bar has 5 icons (home, me, people, payroll, more) and works; the upgrade card takes most of the first screen.
- R2 my-subscription (19): bank-transfer card shows an EGYPTIAN IBAN/bank (QNB) to a Saudi company with a personal account-holder name; "Current plan" shows Arabic plan name "روما إتش آر (مجاني)". Shows "10 / 8 active employees" style lines ("الموظفون النشطون 10/8"?) — check: reads "10 / 8" which looks reversed.
- R4 (25/26): users page lists only the admin (English name "Live Tester" under Arabic UI); one tab highlight "الإعدادات" fine. Balance sheet balances (63,940 = 8,340 VAT + 55,600 profit), shows cash 21,965 and customers 41,975. 3 customers and 4 invoices (2 cash-paid, 2 credit) were added; VAT 15%.
- Language: all in-app screenshots were taken with the Arabic UI (language saved as ar) except the home pages 01/02, which are English by default. Public pages 03–05 are Arabic via the language button.
- Public pages: 01 home page is dark-themed with 6 cards (RomaERP, Roma POS, Roma Accounting, Roma HR, Roma AI, Roma Tools), the Arabic button is top left; 4th row text in cards is fine. QR (06): see top.
- 06: the QR <img> points to api.qrserver.com. In MY sandbox the image did NOT load (broken-image icon and "QR code" alt text, naturalWidth 0) because this environment's network proxy blocks api.qrserver.com, so I cannot say whether it loads for real customers. If that third-party site is blocked or down, customers see a broken image. 06a/06b are extra crops of the prices and the QR section.

## Verification 2026-12-22

Re-check of the just-deployed fixes on https://romagroup.app, using only the existing test companies R3 (`livetest-r3-2026-12-21`) and R1 (`livetest-r1-2026-12-21`). Playwright chromium (deviceScaleFactor 2) plus API calls (Bearer + `X-Company-Code`). Nothing deleted or cancelled, no `/system`, no email, no payment.

| # | Check | Result | Evidence |
|---|---|---|---|
| 1 | R3 `/company-profile`: fill, save, reload; invoice PDF header | **PASS** | Filled all 7 fields (names, tax 123-456-789, CR 55555, address, city, phone). Save showed "Saved." (English UI; the Arabic wording was not seen because the UI was in English). After reload all 7 values persisted. `GET /api/sales/invoices/{SI-000002}/pdf` → 200 `application/pdf`. Page 1 header shows "شركة النور للتجارة", "Al Nour Trading Co", tax number, address "12 شارع التحرير، القاهرة", phone 01000000000 and commercial register 55555. Screenshot: `30-r3-invoice-pdf-with-company-details.png`. Note: `pdftotext` returns the tax number reversed (789-456-123) because of RTL text extraction; the rendered PNG reads 123-456-789. |
| 2 | R1 `/restaurant-portal/company-profile` (menu group "Company") | **PASS** | Name 'مطعم الورد', address '5 شارع الجمهورية', city 'الجيزة', phone '01111111111'. "Saved." shown; after reload all values persisted (English name, tax and register stayed as before). |
| 3 | R1 `/restaurant/pos` on 390x844 | **PASS (minor cosmetics)** | `scrollWidth` 390 = `innerWidth` 390, both on the shift/order screen and with an order selected. Order screen is stacked vertically: header buttons, open-orders rail, menu, ticket. Screenshot: `31-r1-pos-phone-stacked.png`. Cosmetic issues: the open-orders rail is a horizontal scroller, so the second chip (Table 3) is cut off inside the rail (intended scroll, no page overflow, but nothing signals it scrolls); the order number in the ticket header wraps ("RO-" / "000012"); the barcode field looks unstyled (default border). |
| 4 | `/roma-erp.html` QR (EN and AR) | **PASS** | `img#qrImage` src starts with `data:image/svg+xml` in both languages; `naturalWidth` 150 and `complete` true once the lazy image is scrolled into view (it reports 0 / not complete before scrolling because of `loading="lazy"`). Zero requests to `api.qrserver.com` in both. Screenshot: `32-pricing-qr.png`. |
| 5 | R1 My Subscription, English UI | **PASS** | `/my-subscription` with `lang=en`: "Current plan: Roma POS (free)". No Arabic plan name. |
| 6 | R3 `POST /api/employees` nationality | **PASS** | 'Saudi' → 201, stored as `nationality: "SA"`, `isSaudiNational: true` (employee `LT-SA` was created in R3 and left in place). 'XYZ' → 400 with the Arabic message "الجنسية لازم تكون رمز الدولة من حرفين (مثلاً SA أو EG)." |

NOT TESTED: the AR UI of the company-profile pages, the PIN cashier POS login, opening a new order or billing on the phone POS (only an existing open order was selected).

## Cashier phone 2026-12-23

Read-only check of `/restaurant/pos` on https://romagroup.app at 390x844 (deviceScaleFactor 2, mobile+touch), test company R1, logged in through `/login` (company code + email + password). A shift was already open with two open orders (Table 5 `RO-000012` 239.4, Table 3 `RO-000011` 855). I only clicked the existing chip "Table 5"; nothing was created, billed, changed or deleted. No `/system`, no email.

Screenshots: `40-pos-phone-top.png` (header, barcode field, open-orders row), `41-pos-phone-orders-row.png` (close-up of the rail), `42-pos-phone-ticket.png` (ticket panel), `43-pos-phone-full.png` (full page).

| Check | Result |
|---|---|
| `documentElement.scrollWidth` vs `innerWidth` | 390 vs 390, no horizontal page overflow |
| `.barcode-input` | exists; `border: 1px solid rgb(15, 107, 87)` (green), radius 6px. It is styled now; it also shows a thicker green focus ring in 40 because it is auto-focused |
| `.pos-order-number` white-space | `nowrap`; text `RO-000012` on one line (height 24.8px = one line of 24.8px line-height) |
| Open-orders rail (`.pos-orders-rail`) mask-image | yes: `linear-gradient(90deg, #000 0, #000 calc(100% - 28px), transparent 100%)`; overflow-x auto, scrollWidth 831 vs clientWidth 368 |

Fixed compared with 2026-12-22: order number no longer wraps, barcode field has a border, rail now fades at its right edge (41), so the second chip is hinted as scrollable.

Still looks wrong or unpolished:
- Ticket header (42): the row of icon buttons is wider than the card; the last button (">" or similar) is cut off at the right edge, and the buttons sit tight against the "Table 5" title. The row is probably a horizontal scroller with no fade like the rail has.
- The selected chip (Table 5) is clipped by the fade on its right edge (the green fill itself fades out), which looks slightly odd; the second chip (Table 3) shows only a sliver.
- The orders row card has a lot of empty padding above/below the single visible chip (rail height about 145px incl. margins at 390px width).
- Category chips mix Arabic and English names (menu data, not a layout bug). Product tiles with long names wrap onto two lines and make tile heights uneven (cosmetic).
- Not tested: PIN cashier login on phone, adding items, billing (read-only rules).

## Cashier phone v2

Read-only re-check of `/restaurant/pos` at 390x844 (dsf 2, mobile+touch), test company R1, login through `/login`, clicked only the existing chip "Table 5" (`RO-000012`, 239.4). Nothing created, billed, changed or deleted; no `/system`, no email.

Screenshots: `44-pos-phone-v2-top.png` (top of screen), `45-pos-phone-v2-ticket.png` (ticket panel header and lines), `46-pos-phone-v2-full.png` (full page).

| Check | Result |
|---|---|
| `documentElement.scrollWidth` vs `innerWidth` | 390 vs 390, no horizontal overflow |
| `.pos-cart-panel` | x 10, w 370 (right edge 380), overflow hidden |
| `.pos-cart-header` | x 25, w 340 (right 365), h 96.6; inside the card |
| `.pos-cart-actions` | x 25, w 340 (right 365), h 28; scrollWidth 340 = clientWidth 340, no hidden overflow |
| Buttons in `.pos-cart-actions` (x / w / right) | 🍳 25/37/62, 🖨 70/34/104, ⚙ 112/32.8/144.8, ⑂ 152.8/29.2/182, ⇄ 190/32.1/222, ⊕ 230/38.7/268.7, ✕ 276.7/32.1/308.8. All 7 are fully inside the card (last right edge 308.8 < 365 / 380) |
| `.pos-orders-rail` | x 10, w 370 (right 380), h 85; scrollWidth 831 vs clientWidth 368 (scrollable) |
| Selected chip (`.pos-order-chip.active`, Table 5) | x 11.1, w 352, right 363.1, h 59. The fade starts at 380-16 = 364, so the chip is fully visible and not covered by the fade |
| `.pos-orders-rail` mask-image | `linear-gradient(90deg, #000 0, #000 calc(100% - 16px), transparent 100%)` (fade shortened from 28px to 16px) |

Fixed since v1: the ticket header buttons now wrap below the title and all fit inside the card; the selected chip is no longer clipped by the fade; the rail is compact (85px).

Still unpolished:
- Ticket header buttons are bare glyphs with no text; 🍳 renders like a magnifier and ⑂ / ⇄ / ⊕ are hard to guess without a tooltip. Fine functionally, unclear for a new cashier.
- Chip Table 5 is almost full-width, so Table 3 is only a sliver at the right edge (hinted by the fade, but easy to miss).
- Barcode field keeps a thick focus ring (auto-focus), which looks heavy on a phone and can open the on-screen keyboard immediately.
- Category chips mix Arabic and English names (menu data); product tile text wraps to two lines (cosmetic).
- Not tested (read-only): PIN cashier login on phone, adding items, billing.

## Cashier phone v3

Phone 390x844, DPR 2, mobile+touch (`(pointer: coarse)` matches), test company R1, Table 5 open order selected. Read-only. Screens: `47-pos-phone-v3-top.png`, `48-pos-phone-v3-ticket.png`, `49-pos-phone-v3-full.png`.

| Check | Result |
|---|---|
| `scrollWidth` vs `innerWidth` | 390 vs 390, no horizontal overflow |
| `.pos-cart-actions` button labels (`::after` content) | "Kitchen ticket", "Print receipt", "Printing settings", "Split Bill", "Move to another table", "Merge with another check", "Cancel Order" (icons kept next to the names) |
| Rows occupied | 4 rows (top 690 / 724 / 758 / 792): 2 + 2 + 1 + 2 buttons |
| Cut off by card edge | None. Card right edge 380; widest button right edge 330 |
| `document.activeElement` | The selected order chip button (`.pos-order-chip.active`), NOT the barcode input, so no on-screen keyboard / focus ring on touch |

Fixed since v2: buttons now show their names; barcode field no longer auto-focuses on touch.

Still unpolished:
- Wrapped buttons take 4 rows (~140px) before the ticket lines; "Move to another table" and "Merge with another check" are wide and each sit mostly alone. Shorter labels (e.g. "Move", "Merge") would fit 2 rows.
- 🍳 still renders like a magnifier; ⑂ glyph is small.
- Chip Table 5 is near full width, so the next chip is only a sliver.
- Category chips mix Arabic and English (menu data); product names wrap to two lines.
- Not tested (read-only): PIN cashier login on phone, adding items, billing.

## Cashier phone v4

Phone 390x844, DPR 2, mobile+touch, test company R1, Table 5 open order selected (English UI). Read-only. Screens: `50-pos-phone-v4-top.png` (viewport at scroll top), `51-pos-phone-v4-ticket.png` (`.pos-cart-panel` element only), `52-pos-phone-v4-full.png` (full page). The three PNGs are different images (distinct sha256).

| Check | Result |
|---|---|
| `scrollWidth` vs `innerWidth` | 390 vs 390, no horizontal overflow |
| `.pos-cart-actions` `::after` labels | "Kitchen ticket", "Print receipt", "Printing settings", "Split Bill", "Move", "Merge", "Cancel Order" (move/merge now one word) |
| Rows occupied | 3 rows (top 690 / 724 / 758): 2 + 3 + 2 buttons (was 4 rows in v3) |
| Cut off by card edge | None. Card right edge 380; widest button right edge 317 |
