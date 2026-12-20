# Live test B (HR free plan) — 2026-12-20

Target: https://romagroup.app, real UI (Playwright chromium, desktop 1280x900 and phone 390x844), plus direct API calls.
No repository code was changed. Nothing was deleted or cancelled. No email was sent. No payments.
Screenshots of the run are in the session scratchpad (not committed).

## Test companies created (owner can delete them)

| Label | Company code | Admin email | Country |
|---|---|---|---|
| B1 | `livetest-b1-2026-12-20-9848` | lt.b1.okhuu6@example.com | Saudi Arabia |
| B2 | `livetest-b2-2026-12-20` | lt.b2.5x8fb0@example.com | Egypt |
| B1 first attempt (possible orphan) | unknown (probably `livetest-b1-2026-12-20-<4 digits>`) | lt.b1.npmmy6@example.com | Saudi Arabia |

Password for all: `Test#2026-Roma1`.

The first B1 signup attempt was submitted once, but my script stopped waiting after 8 seconds. The real signup takes about 32 seconds. I never saw its response, so that company may exist and I do not know its code. Please look for the name "LiveTest B1 2026-12-20" and the email above. The second B1 attempt is the company listed first in the table. This broke the "one signup per company" rule once, because the first result was unobservable.

Data left in B1: 10 employees (EMP-001 to EMP-010), department DEP-100, position POS-100, one approved leave request, an attendance record, one draft payroll run for **January 2026** (picked by mistake, not cancelled per the rules), and the December 2026 payroll run, now Posted.

## B1 — Free HR, Saudi Arabia

| # | Check | Result | Evidence |
|---|---|---|---|
| B1.1 | Signup at /start-trial?product=hr | PASS (slow) | HTTP 200, lands on /people. Took about 32 s, with the button showing "Setting up your account…". The B2 signup took about 20 s. |
| B1.2 | No 404 shown on People home | PASS | Dashboard rendered with no error text. Console clean on load. |
| B1.3 | "Create your own employee profile" notice | NOT TESTED | No notice appeared. The owner already has a profile (EMP-001, "1 active employee"). |
| B1.4 | `GET /api/my-subscription/free-expiry` | PASS | `{"endsAtUtc":"2027-06-20T11:23:07","readOnlyUntilUtc":"2027-07-04T11:23:07","daysLeft":182,"phase":"Free"}` |
| B1.5 | Free-period banner not visible yet | PASS | No banner on /people (desktop and phone). B2 also has none. |
| B1.6 | Departments (create) | PASS | DEP-100 "Sales" created in the UI. DEP-000 General Management exists by default. |
| B1.7 | Positions (create) | PASS | POS-100 "Sales Rep" created. The position dropdown only fills after a department is chosen. |
| B1.8 | Add employees up to the free limit | PASS | EMP-002 to EMP-010 created in the UI. The owner counts as EMP-001, so there are 10 of 10. Nationality is a required field. |
| B1.9 | 11th employee blocked with a clear message | PASS with a note | HTTP 400 on POST /api/employees. Message (in Arabic even though the UI is English): "النسخة المجانية (Roma HR) بتشمل 10 موظفين. للمزيد رقّي لباقة HR المدفوعة من «اشتراكي»…". On the phone dashboard a red banner "You have reached the free limit: 10 of 10 employees." was also shown (English). |
| B1.10 | Employee details / documents | NOT TESTED | I did not open employee detail or document upload. The list shows Edit, Upload Reference Photo, Allowances & Deductions. |
| B1.11 | Attendance check in / check out (mock geolocation 24.7136, 46.6753) | PASS (expected flag) | Both actions worked. The UI shows "Check In — Outside Range" because no work location is set. The history table was not inspected row by row. |
| B1.12 | Leave request by employee, approval by owner | PASS | Request created as "Leave 12/28–12/30" (Pending), approved in /people/employee-requests. Balance changed from 21 to 18 days. The owner approved their own request, which is allowed. A separate employee login was not tested. |
| B1.13 | Employee advance / request | NOT TESTED | Request types are only Leave / Sickness / Permission / Other. There is a separate "Employee debts" page that I did not test. |
| B1.14 | Payroll for the current month: create and view | PASS | New run "December 2026 payroll", 10 employees, total net 40,612.5. Per employee 5,000 basic, 487.5 GOSI, 4,512.5 net, which is consistent with 9.75% GOSI for Saudi nationals. Approve and Post both worked (status Approved, then Posted). |
| B1.15 | Payslip | **FAIL** | Payslip button shows "Request failed with status code 500". Direct API `GET /api/payroll/{run}/payslip/{employeeId}?lang=en` and `?lang=ar` return 500 for every employee tried (4 of 10: three with salary 5,000 and the owner with salary 0). Body: `{"error":"حدث خطأ غير متوقع."}`. I could not see the server log. |
| B1.16 | Reports page | PASS | Labor Report: Total Revenue 0, Total Payroll 40,612.5, "No data" for % of sales. Other report pages were not looked for. |
| B1.17 | 2nd user blocked | PASS with a note | HTTP 400. Message: "النسخة المجانية (Roma HR) بتشمل 1 مستخدم. للمزيد رقّي الباقة من «اشتراكي»…" (Arabic only). |
| B1.18 | My Subscription shows the free HR plan | PASS | Plan "روما إتش آر (مجاني)", Status Active, Users 1 / 1, Active employees 10 / 10. |
| B1.19 | Upgrade card values / paid HR price (Gulf 49 SAR) | **FAIL / not shown** | The page shows no paid HR plan price. The dashboard upsell card shows only Essential (149, launch 99 SAR) and Business (249, launch 199 SAR), i.e. full-system plans. The 49 SAR price appears only on the public page. |
| B1.20 | Phone bottom bar with group sheets | PASS | Dashboard / Me / Employees / Payroll / More. Each opens a sheet with the right links (e.g. Me: Attendance, My Requests, My schedule…). |
| B1.21 | Desktop topnav hover dropdowns | PASS | All 5 groups open on hover with the expected items. |

### B1 issues found on My Subscription (free HR, SAR)

1. `/api/my-subscription` reports `includedUsers: 10`, but the page says Users 1 / 1 and the error says 1 user. The two numbers disagree.
2. Section "Extras & upgrade" shows "Extra employees 1 / 1 in your plan, **$5** each, per month". This is inconsistent with 10 / 10 employees, and "$" appears for a SAR company.
3. The text "Your card subscription is active and renews automatically…" appears for a free plan with no card.
4. The free-plan text says "Accounting, sales, purchasing and reports are free within monthly limits", which is wrong for the free HR plan.
5. Bank details shown to a Saudi company are an Egyptian QNB account (IBAN EG71…). This may be intended for the owner's account.
6. The Users page shows "Not linked" for the owner, although the dashboard counts the owner as EMP-001. I did not test whether that link is really missing.

## B2 — Free HR, Egypt

| # | Check | Result | Evidence |
|---|---|---|---|
| B2.1 | Signup | PASS | HTTP 200, about 20 s, lands on /people. |
| B2.2 | free-expiry | PASS | `phase: Free`, `daysLeft: 182`, `endsAtUtc: 2027-06-20T11:32:52`. |
| B2.3 | Free-period banner hidden | PASS | None on the dashboard. |
| B2.4 | My Subscription | PASS (partly) | Currency EGP. Plan "روما إتش آر (مجاني)". Active employees 1 / 10. InstaPay number shown. |
| B2.5 | Paid HR price (399 EGP) on the page | **FAIL / not shown** | Not on My Subscription. The dashboard upsell shows Mini 499 EGP/month and Essential 999 EGP/month (full-system plans), not 399 EGP. |

## B3 — Public pages (visitor)

| # | Check | Result | Evidence |
|---|---|---|---|
| B3.1 | /roma-hr.html EN | PASS | "49 SAR / month"; "In Egypt: 399 EGP / month (up to 25 employees, 20 EGP per extra employee)"; "UK and Guernsey: £29 / month"; "Free for 6 months, up to 10 employees, no credit card". |
| B3.2 | No founding offer | PASS | The words "founding" / "تأسيس" are not on the page. |
| B3.3 | /roma-hr.html AR | PASS | `lang=ar dir=rtl`; 49, 399 جنيه, £29 and "مجاني 6 شهور" present. |
| B3.4 | Home page card linking to HR | PASS | Home has a link `roma-hr.html` ("HR Roma HR…"). |
| B3.5 | Raw translation keys | PASS | None found on the 3 public/app pages scanned (EN and AR), nor on the People dashboard in AR. |
| B3.6 | AR/EN toggle | PASS | App: AR switches to `dir=rtl`. Public HR page: `#langToggle` works. |
| B3.7 | Light/dark | PASS for the app; **note** for the public page | App dark mode works (background 241,245,243 to 12,21,18). /roma-hr.html has no theme toggle and stays light under a dark system setting. |

## Console errors and HTTP >= 400 seen

| Where | Error | Expected? |
|---|---|---|
| POST /api/employees (11th employee) | 400 | Yes, free limit |
| POST /api/users (2nd user) | 400 | Yes, free limit |
| GET /api/payroll/{run}/payslip/{employee}?lang=en / ar | **500** | No, see B1.15 |
| GET /api/warehouses on /people/users (B1) | **403** (twice, plus a console "Failed to load resource") | No: an HR-only page requests a warehouse list the user cannot read |
| Other pages (dashboard, departments, positions, employees, attendance, requests, payroll, report, subscription, B2 pages, public pages) | none | |

## Not tested / could not test

- Employee documents and detail views; face reference photo upload.
- The "create your own employee profile" notice (it did not appear).
- Employee advance requests (no such request type; Employee debts page untested).
- A separate employee login (leave was requested and approved by the owner).
- Last-30-days free-period banner (cannot be reached from day 0).
- Working Gulf-price paid HR upgrade flow, because no paid HR price is shown inside the app.
- Root cause of the payslip 500 (no server log access).
