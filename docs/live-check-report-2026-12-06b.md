# Live check report 5 — 2026-12-06

## ملخص (مصري)
- اتعملت شركة تجريبية Full: كود الشركة `qa-roma-full-1206e`. الشركة دي تجريبية (throwaway) وهتتشال لوحدها بقاعدة عدم النشاط 15 يوم.
- أدمن من غير ملف موظف: `GET /api/employees/me` رجّع 404 كما متوقع. صفحة `/people` فتحت من غير `.alert-error` ومن غير 400 على `/employee-requests/mine` و `/my-leave-balance`. بس فيه 404 على `/api/employees/me` (متوقع، بيتنادى مرتين) بيظهر كـ console error.
- الملاحظة "لازم يكون ليك ملف موظف" ظاهرة والزرار "أنشئ ملفي كموظف" موجود.
- **ما اتأكدش**: ضغطة الزرار وبعدها (اختفاء الملاحظة / رصيد الإجازة / أي 4xx) — السكريبت دوّر على زرار بنص غلط (timeout) والباسورد كان في متغير شل واحد واتفقد، فمقدرتش أعيد المحاولة ومعملتش شركة تانية (مصرّح بواحدة بس). محتاج إعادة الفحص ده بشركة/باسورد جديد.
- مسح الصفحات: 56 من 60 نضيفة، والباقي تحت.

## Technical
Signup: POST /api/trial/signup (Country=2, ProductScope=1) → OK, companyCode `qa-roma-full-1206e`.

### Task 2 — /people, admin without employee profile (390x800, ar)
| Check | Result |
|---|---|
| GET /api/employees/me | 404 |
| 4xx on /people load | `GET /api/employees/me 404` x2 (expected). None on `/employee-requests/mine`, `/my-leave-balance` |
| `.alert-error` visible | No |
| Note containing 'ملف موظف' visible | Yes; button text "أنشئ ملفي كموظف" |
| Click create button | NOT executed (my selector looked for 'إنشاء', page uses 'أنشئ'; 30 s timeout). Post-click state unverified |

### Task 3 — route scan (60 routes, 2 s wait)
Clean: 56 / 60. Routes with a finding:

| Route | Final URL | Finding |
|---|---|---|
| /my-profile | /my-profile | GET /api/employees/me 404 (no employee profile; console error) |
| /restaurant/pos | /restaurant/pos | GET /api/employees/me 404 (console error) |
| /login-history | /login-history | False positive of my "login in path" check; no errors, h1 present |
| /people | /people | No h1/h2 rendered (page renders a custom greeting/cards; no errors) |

No 5xx, no redirects to login, no blank pages.

Routes scanned: /, /users, /integrations, /my-profile, /alerts, /support, /my-subscription, /audit-log, /login-history, /einvoicing, accounting (chart-of-accounts, journal-entries, trial-balance, income-statement, balance-sheet, cash-flow, vat-summary, fiscal-periods, budgets, fixed-assets, general-ledger, executive-brief), sales (customers, invoices, quotations, orders, aging), purchasing (vendors, invoices, orders, aging), inventory (items, warehouses, movements, warehouse-stock, reports/stock-valuation), restaurant (menu, tables, reservations, pos, kitchen, restaurant-portal), hr (employees, departments, payroll, attendance), people (/people, calendar, attendance, my-requests, my-schedule, employees, departments, payroll, employee-requests, subscription, users, recruitment), review/close-checklist, assistant/chat.

The test company is throwaway and will be removed by the 15-day inactivity rule.
