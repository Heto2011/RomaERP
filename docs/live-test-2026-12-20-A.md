# Live test A — 2026-12-20 (https://romagroup.app)

Method: two real signups through the UI (Playwright chromium), then the same flows driven with authenticated API calls (Bearer token + `X-Company-Code`) plus UI page walks. Only my own test companies were touched. No `/system` page or key, nothing deleted or cancelled, no email sent, no payment. Mini plan, extras purchase and plan upgrades were **not** exercised (they would change billing).

## Companies created (owner: please delete)

| Tag | Company name | Company code | Admin email | Password |
|---|---|---|---|---|
| A1 Accounting, Saudi Arabia | LiveTest A1 2026-12-20 | `livetest-a1-2026-12-20-4931` | lt.a1.tf1h6y@example.com | Test#2026-Roma1 |
| A2 Full ERP, Egypt | LiveTest A2 2026-12-20 | `livetest-a2-2026-12-20-9629` | lt.a2.1cf1ru@example.com | Test#2026-Roma1 |

A1 also has a 2nd user `lt.a1.u2.1797799278261@example.com` (created for the user-limit test). A2 has support ticket #1005 `[live-test] A2 test ticket` (+ one reply). Each signup was run once, HTTP 200, no retries.

## Headline failures

1. **Invoice PDFs return HTTP 500** on the live server: `GET /api/sales/invoices/{id}/pdf` and `GET /api/purchasing/invoices/{id}/pdf` → `500 {"error":"حدث خطأ غير متوقع."}` (A1 and A2). In the UI, clicking "🖨️ PDF" shows the raw text "Request failed with status code 500".
2. **Fiscal years are NOT created ahead**: A2 has only "السنة المالية 2026" (12 periods Jan–Dec 2026). No 2027 year or periods exist.
3. **Payment dated 2027-01-06 fails**: `400 {"error":"لا توجد فترة محاسبية مفتوحة تغطي تاريخ التحصيل."}`.
4. **A sales invoice dated 2027-01-05 is accepted but posted into the December 2026 period**: the UI only offers 2026 periods, so I picked "December 2026" and the server saved it without checking the date against the period range (SI-000003, date 5/1/2027). This is misleading, because the invoice sits in a 2026 period.
5. **Accounting-only company (A1): Users page shows "No data" although the API has 2 users**, and My Profile is blank. The page calls `GET /api/employees` (403) and `GET /api/employees/me` (403).

## Results table

Legend: PASS / FAIL / NOT TESTED.

### A1 — free Accounting company (Saudi Arabia)

| # | Check | Result | Evidence |
|---|---|---|---|
| A1.1 | Signup `/start-trial?product=books`, Saudi Arabia | PASS | HTTP 200, landed on `/` logged in |
| A1.2 | No "Roma Books" anywhere | PASS | No "Roma Books"/"روما بوكس"/"Books" in the text of Home, My Subscription, Sales invoices, and 26 crawled pages |
| A1.3 | Product called "Roma Accounting" in My Subscription | PASS | Section "Your free plan (Roma Accounting)"; user-limit error says "Roma Accounting" |
| A1.4 | Plan name on My Subscription | FAIL (minor) | English UI shows the Arabic plan name "روما أكاونتنج (مجاني)" (API returns only `planNameAr`) |
| A1.5 | Customer with full party form (CR no., address, city, contact, mobile, payment terms, credit limit) | PASS (API) | `POST /api/sales/customers` 200, all fields echoed. UI form `/sales/customers/new` has all those fields (customers have no bank fields; vendors do). I did not fill the UI form by hand |
| A1.6 | Vendor with full form incl. bank | PASS (API) | `POST /api/purchasing/vendors` 200 with bankName and bankAccountNumber |
| A1.7 | Sales invoice | PASS | SI-000001, net 1000, VAT 15% = 150, total 1150, SAR |
| A1.8 | Purchase invoice | PASS | PI-000001, 300 + 45 VAT = 345 |
| A1.9 | Collect payment | PASS | 500 cash, outstanding 650 |
| A1.10 | Manual journal entry | PASS (after a retry) | First try on parent account 1100 → `400 "لا يمكن الترحيل على حساب إجمالي (1100)."` (my mistake, correct rule). Retry 1111 / 3100 → 201, posted 200 |
| A1.11 | Trial Balance | PASS | 8 rows, debit 2995 = credit 2995 |
| A1.12 | Income Statement | PASS | Revenue 1000, net income 1000 |
| A1.13 | Balance Sheet | PASS | `isBalanced: true`, assets 2495 = L+E 2495 |
| A1.14 | 3rd user (free limit 2) clear message | PASS | 2nd user OK; 3rd → 400 "النسخة المجانية (Roma Accounting) بتشمل 2 مستخدم. للمزيد رقّي الباقة من «اشتراكي». الباقة الكاملة (Essential) بتشغّل كل الأدوات … من 149 SAR شهرياً." The message is Arabic even though the request language was English (Accept-Language not sent in my API call; not checked in the UI) |
| A1.15 | `GET /api/my-subscription/free-expiry` empty | PASS | HTTP 204, empty body |
| A1.16 | No free-period banner | PASS | Only banner: "You have reached the free limit: 2 of 2 users." (correct, after my 2nd user) |
| A1.17 | Home upgrade card values | PASS with note | Essential 3 branches/10 users 99 SAR (list 149); Business 7/25, 199 SAR (list 249), "Launch price for the first 3 months". Sensible, and the API matches. Struck-through list price is run together as "14999" / "249199" in plain text (visual strike not verified) |
| A1.18 | My Subscription page content | FAIL (minor) | Shows "Your card subscription is active and renews automatically…" on a free plan with no card. Extras shown in **USD** ("$4 each", "$5 each") for a SAR company, with "+ Add" buttons on the free plan. EG bank transfer details (IBAN EG71…, QNB) shown to a Saudi company (could be intended) |
| A1.19 | Sales invoice PDF (UI print/PDF action) | **FAIL** | UI "🖨️ PDF" → `GET /api/sales/invoices/{id}/pdf` = 500; UI shows "Request failed with status code 500". No file/popup/download |
| A1.20 | Sales invoice PDF endpoint | **FAIL** | 500, `application/json`, body `{"error":"حدث خطأ غير متوقع."}` (not `%PDF`) |
| A1.21 | Purchase invoice PDF endpoint | **FAIL** | 500, same body |
| A1.22 | 26 Accounting pages crawled (home, users, profile, alerts, support, my-subscription, CoA, JE, TB, IS, BS, cash flow, VAT, fiscal periods, FX, budgets, fixed assets, customers, invoices, aging, vendors, purchasing, review, opening balances) | PARTIAL | No raw translation keys, no error text. `/users` shows "No data" and `/my-profile` is blank (403s, see Headline 5). `/alerts` calls `GET /api/whatsapp/status` → 403 |
| A1.23 | Mobile 390x844 on My Subscription | PASS | No horizontal scroll (`scrollWidth <= innerWidth`) |

### A2 — Full ERP trial (Egypt, 21-day trial)

| # | Check | Result | Evidence |
|---|---|---|---|
| A2.1 | Signup `/start-trial`, Full system, Egypt, activity picked | PASS | HTTP 200 |
| A2.2 | Fiscal Periods page lists 2026 AND 2027 | **FAIL** | Page lists only "السنة المالية 2026". `GET /api/fiscalperiods/years` returns 1 year; `/api/lookups/fiscal-periods` returns 12 periods (Jan–Dec 2026) |
| A2.3 | Sales invoice dated 2027-01-05 | **FAIL (misleading)** | UI period dropdown has only 2026 months. With an empty period id → 404 "FiscalPeriod (000…) was not found." With "December 2026" selected → 200 and saved (SI-000003, 2027-01-05) in the 2026 period. No "no open fiscal period" error, but only because the date is never checked against the period |
| A2.4 | Payment dated 2027-01-06 | **FAIL** | `400 {"error":"لا توجد فترة محاسبية مفتوحة تغطي تاريخ التحصيل."}` |
| A2.5 | Customer | PASS | C-LT2 |
| A2.6 | Quotation | PASS | QT-000001 |
| A2.7 | Quotation → sales order | PASS | `from-quotation` SO-000001, confirm OK |
| A2.8 | Sales order → invoice | PASS | `convert` 200, status 4 |
| A2.9 | Quotation PDF | NOT TESTED / FAIL-by-design | There is no server PDF endpoint (`GET /api/sales/quotations/{id}/pdf` → 404). The UI "Print" is a browser print, which I did not open |
| A2.10 | Purchase invoice PDF | **FAIL** | `GET /api/purchasing/invoices/{id}/pdf` → 500 |
| A2.11 | Sales invoice PDF | **FAIL** | `GET /api/sales/invoices/{id}/pdf` → 500 |
| A2.12 | Purchase order create / edit | PASS | PO-000001 created, edited (qty 5→6, expected date) → 200 |
| A2.13 | PO → purchase invoice | PASS | approve 200, convert 200 (status 3). No separate "receipt" step tested |
| A2.14 | Purchase note | PASS | PR-000001 (return) on PI-000002 |
| A2.15 | Recurring invoice | PASS (create only) | "LT monthly" starts 2027-01-01. Issue/skip not tested |
| A2.16 | Work order | PASS (create only) | WO-000001. Status change/delivery not tested |
| A2.17 | Item with barcode | PASS | ITM-LT1, barcode 6221234567890 |
| A2.18 | Barcode label page | PASS | "Print barcode labels" panel opens on `/inventory/items`, lists the item, notes EAN-13 vs Code 128, shows the barcode graphic. Not printed |
| A2.19 | Support ticket + reply | PASS | Ticket #1005 `[live-test] A2 test ticket`, reply added to the thread (both 200) |
| A2.20 | My Subscription: Egypt plan prices Mini 499 / Essential 999 | NOT TESTED | The trial company's page shows "Essential", status "Free trial", period to 1/10/2027, "Each extra: 200 EGP / month" (branch), "100 EGP / month" (user). There is no plan list, so Mini 499 / Essential 999 are not shown to a trial company. Prices exist in code (`SubscriptionPriceList.cs` Mini EGP 499) and the plans endpoint is system-only. `GET /api/my-subscription/upgrade-offer` → `show:false`, so no upgrade card for a trial |
| A2.21 | Extras NOT purchasable on Mini | NOT TESTED | The company is on Essential trial. `GET /api/my-subscription/extras` → `enabled:false` (extras are off during the trial) |
| A2.22 | Topnav crawl of 122 routes (accounting, sales, purchasing, inventory, HR, reports, settings, review, assistant) | PASS with notes | 102 pages `ok`. 20 flagged: 14 are short pages that are empty states or report forms awaiting "View Report" (income statement, balance sheet, cash flow, VAT summary, cost-center analysis, depreciation runs, HR departments/positions/employees, warehouses, movements, stock valuation, sales notes, approvals). No raw translation keys (the two "rawkeys" hits are email addresses). No "Roma Books". Real errors: `/hr/attendance` → `GET /api/attendance/mine` 400 + uncaught "Request failed with status code 400" (admin has no linked employee). `/my-profile` → `GET /api/employees/me` 404 and an almost empty page |
| A2.23 | Language toggle AR/EN | PASS | On `/sales/invoices`, `/accounting/trial-balance`, `/purchasing/vendors`: `dir=rtl lang=ar`, nav and headers translated, toggled back |
| A2.24 | Light/dark theme on 3 pages | NOT TESTED | Found the "Dark mode" button but I did not click through it on 3 pages |
| A2.25 | Mobile 390x844 on key screens | NOT TESTED for A2 | Only A1 My Subscription checked |

## Console and API errors seen (status >= 400, console errors)

A1 (UI, browser):
- `GET /api/employees` 403 (home, `/users`) and `GET /api/aiassistant/pending-approval` 403 (home): console "Failed to load resource … 403"
- `GET /api/employees/me` 403 (`/my-profile`), `GET /api/whatsapp/status` 403 (`/alerts`)
- `GET /api/sales/invoices/{id}/pdf` 500 (clicking PDF)

A1 (API):
- `POST /api/journalentries` 400 "لا يمكن الترحيل على حساب إجمالي (1100)." (my error)
- `POST /api/users` 400 free-limit message (expected)
- `GET /api/auth/me` 404 (route does not exist; my probe)
- `GET …/sales/invoices/{id}/pdf` 500, `GET …/purchasing/invoices/{id}/pdf` 500

A2 (UI):
- `/hr/attendance`: `GET /api/attendance/mine` 400 + `pageerror: Request failed with status code 400`; `GET /api/employees/me` 404
- `/my-profile`: `GET /api/employees/me` 404

A2 (API):
- `POST /api/sales/invoices/{id}/payments` 400 "لا توجد فترة محاسبية مفتوحة تغطي تاريخ التحصيل." (payment 2027-01-06)
- `POST /api/sales/invoices` 404 "FiscalPeriod (000…) was not found." (empty period id, my probe)
- `GET /api/sales/quotations/{id}/pdf` 404 (no such endpoint), `GET /api/my-subscription/plans` 404 (no such endpoint)
- `POST /api/support/tickets` 400 (my first call with an empty body, then the correct multipart call returned 200)
- `GET …/purchasing/invoices/{id}/pdf` 500, `GET …/sales/invoices/{id}/pdf` 500

## Could not test / not done

- Mini plan prices (499/999 EGP) and "extras not purchasable on Mini": not visible to a trial company, and switching plans would change billing.
- Quotation PDF as a file: the UI uses a browser print and I did not open it.
- Recurring invoice issuing, work-order delivery, goods receipt as its own step, the e-invoice submission.
- Light/dark on 3 pages and phone viewport for A2 screens.
- Filling the customer/vendor party forms by hand in the UI (the API accepted every field, and the form exposes them).
- The free-limit message in English (my API call sent no language header).
