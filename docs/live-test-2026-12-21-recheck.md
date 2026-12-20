# Live re-check — 2026-12-21 (romagroup.app)

Method: four real signups through the UI (Playwright chromium, one attempt each, no rate-limit message), then authenticated API calls (Bearer + `X-Company-Code`) and UI walks. Only my own test companies were touched. No `/system` page or key, nothing deleted or cancelled, no email, no payment. No repository code changed.

## Test companies (owner: please delete)

| Tag | Company code | Admin email | Password | Signup time |
|---|---|---|---|---|
| R1 free POS, Egypt | `livetest-r1-2026-12-21` | lt.r1.z9ndyt@example.com | Test#2026-Roma1 | 27 s |
| R2 free HR, Saudi Arabia | `livetest-r2-2026-12-21` | lt.r2.vf248i@example.com | Test#2026-Roma1 | 26 s |
| R3 Full ERP trial, Egypt | `livetest-r3-2026-12-21` | lt.r3.5jbanw@example.com | Test#2026-Roma1 | 25 s |
| R4 free Accounting, Saudi Arabia | `livetest-r4-2026-12-21` | lt.r4.8elgx9@example.com | Test#2026-Roma1 | 12 s |

R1 also has cashier "Cashier One" (PIN 4821), 2 menu items, one billed order (SI-000001, 136.80) and one closed shift. R2 has employees EMP-001 (owner) and EMP-002 (6000) and an approved payroll run for December 2026. R3 has customer C-LT3, vendor V-LT3, SI-000001/000002, PI-000001.

## Result summary

All checks PASS. Minor findings are listed under "Minor issues". The PDF fix, POS access fix, fiscal-year fix and invoice date/period validation all work live.

## Results

| # | Check | Result | Evidence |
|---|---|---|---|
| 1a | Sales invoice PDF (API) | **PASS** | R3 `GET /api/sales/invoices/{id}/pdf` → 200, `application/pdf`, starts `%PDF-1.4`, 113,779 bytes. **First PDF 2.93 s**, second call 0.80 s |
| 1b | Sales invoice PDF (UI action) | **PASS** | R3 `/sales/invoices`, click "PDF" → browser download `SI-000002.pdf` in 1.6 s, no error text |
| 1c | Purchase invoice PDF | **PASS** | R3 `GET /api/purchasing/invoices/{id}/pdf` → 200 `%PDF-`, 122,396 bytes, 0.87 s then 0.85 s (the sales PDF had already warmed Chromium) |
| 1d | Payslip PDF EN + AR | **PASS** | R2: 2 employees, payroll run Dec 2026 created (201), approved (200). `GET /api/payroll/{run}/payslip/{emp}?lang=en` and `lang=ar` for both employees → 200 `application/pdf`, `%PDF-` (en 58,593 / 61,099 B; ar 96,652 / 115,256 B), 0.8–0.9 s each |
| 2a | `/restaurant/pos` opens real POS for owner | **PASS** | R1 owner: shows "Open Cashier Shift … Opening Float … Open Shift & Start Selling", no "isn't linked" message |
| 2b | Cashier with PIN, `/pos-login`, POS opens | **PASS** | `POST /api/users/pos-cashier` 200; PIN 4821 at `/pos-login` → redirected to `/restaurant/pos`, shift screen shown |
| 2c | POS UI: open shift, add item, pay cash, close shift | **PASS** | Opened shift with float 100; New Order (Takeaway, main warehouse); tapped "Beef Burger" (120 + 14% VAT = 136.80); Bill Order, Cash, December 2026, Confirm Billing → invoice SI-000001 total 136.80; Close Shift counted 236.8 → "Expected 236.8, Counted 236.8, Variance 0" |
| 2d | `GET /api/employees/me` no longer 403 | **PASS** | Cashier: 200 (EMP-001). Owner (no employee record): **404** `{"error":"Employee (…) was not found."}`, not 403. The POS screen handles it and opens |
| 2e | R1 home dashboard: no 403 console errors | **PASS** | Zero responses ≥ 400 and zero console errors loading `/` (employees / trial-balance are no longer requested) |
| 3a | `GET /api/fiscalperiods/years` lists current year and 2027 | **PASS** | R3: 2027 (12 periods) and 2026 (12 periods) |
| 3b | Invoice dated 2027-01-05 with the January 2027 period, then payment dated 2027-01-06 | **PASS** | Invoice SI-000002 created 200; `POST /sales/invoices/{id}/payments` 300 dated 2027-01-06 → 200 |
| 3c | Invoice dated 2027-01-05 with a 2026 period id refused | **PASS** | 400 `{"error":"تاريخ الفاتورة خارج الفترة المحاسبية المختارة. اختار الفترة اللي بتغطي التاريخ ده."}` (invoice date is outside the chosen period). Message is in Arabic although `Accept-Language: en` was sent |
| 3d | R1/R2 (and R4) get 2027 periods at signup | **PASS** | `GET /fiscalperiods/years` returns 2027 (12) + 2026 (12) for R1, R2, R4. R1 POS billing dialog also lists January–December 2027 |
| 4a | R1 My Subscription: free end date + days left | **PASS** | "Free period ends 6/20/2027 (182 days left)"; API `free-expiry` daysLeft 182 |
| 4b | R1 paid version price | **PASS** | "Paid version 249 EGP / month · up to 4 users" |
| 4c | R2 My Subscription: end date, days, price | **PASS** | "Free period ends 6/20/2027 (182 days left)"; "Paid version 49 SAR / month · up to 25 employees" |
| 4d | No extras card with $ prices, no "card subscription is active" text | **PASS** | R1 and R2 page text contains no `$` and no "card subscription is active" |
| 4e | Home upgrade card shows the paid version line | **PASS** | R1: "The paid version of your product: 249 EGP / month, up to 4 users." R2: "The paid version of your product: 49 SAR / month, up to 25 employees." |
| 5 | R4 `/users` lists users | **PASS** | Row with the admin (lt.r4.8elgx9@example.com, Admin, Not linked, All branches / Main Warehouse); `GET /api/users` 200 |
| 6 | `/roma-erp.html` says Roma Accounting, no Roma Books | **PASS** | Strip reads "Free accounting — Roma Accounting … POS: free for 6 months (1 branch and 2 users)"; "Roma Books" not on page |

## Minor issues seen (not blockers)

- R1 and R2 My Subscription "Current plan" row shows the Arabic plan name in the English UI ("روما بوس", "روما إتش آر (مجاني)").
- R1 free POS plan allows 2 users, so after adding one cashier the home page shows "free limit: 2 of 2 users" (expected). The paid version line says "up to 4 users".
- R2 home upgrade card: the struck-through list price runs together with the price in plain text ("14999 SAR", "249199 SAR"); visual strike-through not verified.
- Fiscal-period mismatch error is Arabic even with `Accept-Language: en`.
- R4 (Accounting-only) `/users` and `/my-profile` still request `GET /api/employees` (403) and `GET /api/aiassistant/pending-approval` (403), and `/my-profile` requests `employees/me` (404). Page content is correct, only console noise.

## Console / API responses ≥ 400

| Where | Response |
|---|---|
| R1 `/restaurant/pos` (owner, no employee record) | `404 GET /api/employees/me` — "Employee … was not found." (the UI copes; the old 403 is gone) |
| R1 API probe | `404 GET /api/cashiershifts/current` (no open shift after closing; expected) |
| R3 fiscal test (intended) | `400 POST /api/sales/invoices` date outside chosen period |
| R4 `/users`, `/my-profile` | `403 GET /api/employees` (x2), `403 GET /api/aiassistant/pending-approval`, `404 GET /api/employees/me` |
| My probes of non-existent routes (my mistake) | `404 /lookups/departments`, `/lookups/positions`, `/lookups/accounts` |
| Home `/` of R1, R2, R3; `/sales/invoices`, `/purchasing/invoices` of R3; My Subscription of R1/R2 | none |

## Timings

- First PDF produced on R3 (first PDF request on the server in my session): 2.93 s; same invoice again 0.80 s. Purchase PDF 0.87 s, payslips 0.8–0.9 s. The first request might not have been the first ever on the server, since other users or earlier tests may have warmed Chromium.
- Signup: 12–27 s (UI button waits for the API).

## NOT TESTED

- Kitchen display, tables, delivery and other restaurant screens; only the POS shift flow was done in the UI. The menu was created by the API (`menu/import`), not the setup wizard UI.
- Dine-in orders, discounts, card payments and printing.
- Arabic UI, mobile layout, dark mode.
- Purchase payments and payroll posting to the ledger (the run was approved but not posted).
- No-timeout behaviour of PDFs under load or with many lines.
