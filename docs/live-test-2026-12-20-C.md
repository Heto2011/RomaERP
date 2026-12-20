# Live test C — 2026-12-20 (romagroup.app)

Tester: automated Playwright (chromium) + direct API calls, acting as a new Egyptian restaurant owner.
No repository code was changed. No system pages/keys used. No email sent, no real payment, no printing, nothing deleted or cancelled.

## Test companies created (please delete)

| Company code | Name (EN) | Admin email | Password | Notes |
|---|---|---|---|---|
| `livetest-c1-2026-12-20` | LiveTest C1 2026-12-20 | `lt.c1.ioause@example.com` | `Test#2026-Roma1` | Free Roma POS, Egypt. Only company created (one signup). Also holds cashier "Cashier One" (PIN 1234), vendor "Meat Supplier Co", 5 menu items, 2 tables, 2 raw items, 2 billed orders (SI-000001, SI-000002), 1 closed shift, 1 applied stock count. |

Note: the signup form was still showing "Setting up your account..." 12 s after clicking submit, so I closed the browser. The company was created fine (login worked afterwards), so the signup itself works but is slow (more than 12 s).

## Results

### C1 — Free ROMA POS company

| # | Check | Result | Evidence |
|---|---|---|---|
| 1 | Signup `/start-trial?product=pos`, country Egypt | PASS (slow) | Company `livetest-c1-2026-12-20` created, login by API with the same password returned 200, admin role. UI button stayed on "Setting up your account..." for over 12 s. |
| 2 | `GET /api/my-subscription/free-expiry` | PASS | `{"endsAtUtc":"2027-06-20T11:23:11Z","readOnlyUntilUtc":"2027-07-04...","daysLeft":182,"phase":"Free"}` |
| 3 | Free-period banner NOT visible on home | PASS | No "free period / days left" text on `/`. |
| 4 | Restaurant setup: menu (5 items, 3 categories) | PASS (API) | `POST /restaurant/menu/import` created 5, 3 new categories, 0 errors. UI wizard `/restaurant/setup` loads with 3 steps (menu, tables, cashier). UI wizard itself not clicked through. |
| 5 | Tables | PASS (API) | Tables 1 and 2 created. |
| 6 | Cashier with PIN | PASS (API) | `POST /users/pos-cashier` ok, got an employeeId, `hasPosPin:true`. |
| 7 | `/pos-login` PIN page loads | PASS | Page shows company code + keypad. PIN 1234 logs in and redirects to `/restaurant/pos`. |
| 8 | **POS screen usable** | **FAIL (blocker)** | `/restaurant/pos` (owner AND PIN cashier) shows only: "Your account isn't linked to an employee record — it needs to be linked before you can use the POS." Cause: `GET/POST /api/employees/me` returns **403** `{"error":"This feature is not part of your plan. Upgrade from \"My subscription\" to enable it."}`. In `ProductScopeAccess.cs` the PosOnly scope blocks `Area.Hr`, and the `employees` URL segment is in Hr, so the POS's own employee lookup is blocked. Screenshot `shots/pos-main.png` (scratchpad). The free POS plan therefore cannot use the POS screen at all in the UI. |
| 9 | Open cashier shift | PASS (API only) | `POST /cashiershifts/open` float 100 → status 1. Not tested in the UI because of #8. |
| 10 | Dine-in order, takeaway order, item note | PASS (API only) | Dine-in table 1: 2× Beef Burger with note "no onions" + Fries. Takeaway: 3× Pepsi. |
| 11 | Item discount | PASS (API only) | 10 EGP line discount → totalDiscount 10, subTotal 210. |
| 12 | Pay cash and invoice | PASS (API only) | Orders billed: RO-000001 total 239.40 (SI-000001), RO-000002 total 68.40 (SI-000002); totals equal subtotal × 1.14 (VAT). |
| 13 | Kitchen: preparing → ready | PARTIAL | API: line status 1→2→3 (Ready) accepted. Kitchen Display screen not exercised with a live order (orders were billed straight away so the open list was empty). |
| 14 | Close shift and variance | PASS (API only) | Counted 560 vs expected 407.80 (100 float + 239.40 + 68.40) → variance +152.20 (correct maths). The variance report screen in the POS UI was not seen (#8). |
| 15 | Inventory: items | PASS | RAW-001 Ground Beef, RAW-002 Burger Buns created (201). |
| 16 | Inventory: second warehouse | PASS (limit) | `POST /warehouses` → 400 Arabic message: free edition (Roma POS) includes 1 branch, upgrade from "My subscription". Only the main warehouse exists, so no warehouse could be created. |
| 17 | **New supplier dialog in purchase receiving** | PASS | `/restaurant/purchase-receiving` → "+ New Vendor" dialog has all 14 fields: Arabic Name, English Name, Commercial register no., Tax Number, Contact person, Phone, Mobile, Email, Address, City, Payment terms (days), Bank name, Account no./IBAN, Notes. After saving, `POST /api/purchasing/vendors` (200) carried every value and `GET /purchasing/vendors` returned all of them (CR-12345, TX-998877, Ahmed Ali, 0223334444, 01011112222, sup@example.com, 12 Nile St, Cairo, 30 days, NBE, EG1234567890, note). |
| 18 | Receive purchase, stock goes up | PASS | UI "Save Receipt": 20 kg Ground Beef at 120 → "Receipt saved", qty 0→20, avg cost 120 (API confirmed). |
| 19 | Physical stock count | PASS (API) | Counted 18 vs system 20 → variance −2 (−240 EGP) → applied → quantityOnHand 18. Count screen not opened in UI. |
| 20 | Low-stock list | PASS | `GET /alerts`: "1 item(s) need reordering ... RAW-002 (0 left; order 100)". Reorder-suggestions screen not opened. |
| 21 | 3rd user limit | PASS | `POST /users` and `POST /users/pos-cashier` → 400 "free edition (Roma POS) includes 2 users ... upgrade from My subscription". The restaurant portal also shows the banner "You have reached the free limit: 2 of 2 users." |
| 22 | 2nd branch limit | PASS | See #16. |
| 23 | My Subscription page | PARTIAL | Shows usage 1/1 branches, 2 users counter, period, invoices, InstaPay number. Issues: plan name shown in Arabic "روما بوس" in the English UI; intro text for the free plan reads "Accounting, sales, purchasing and reports are free within monthly limits... upgrade to a paid plan below" but no paid plans are listed below (`upgradePlans: []`); the free-plan text is the Accounting wording, not POS. API `/my-subscription/extras` returns `branchPrice 4, userPrice 5` for the free POS plan (no currency, purchasable extras exist on free). |
| 24 | Home upgrade card | PASS (with note) | Mini "Up to 1 branch and 5 users, 499 EGP / month"; Essential "Up to 3 branches and 10 users, 999 EGP / month"; "See the plans". No "Roma Books" on this card. Note: card title "Run all the tools together in one company" and the home dashboard of a POS-only company still shows accounting widgets, "Business Health Score" and Purchasing / Reports / Configuration in the top nav. |
| 25 | Plan name wording in app | PASS in app, FAIL on public page | App says "Roma POS (free)" / Arabic "روما بوس". `/roma-erp.html` free strip still says **"Free accounting — Roma Books"** (EN and AR). |
| 26 | Phone bottom bar + group sheets (390×844) | PASS | Restaurant portal: Point of Sale / Dining / Menu & kitchen / Inventory / More; tapping Dining opens a sheet with Reservations, Tables, Loyalty. Inventory portal: Items / Inventory / Reports / More; Inventory sheet shows Warehouses, Internal Manufacturing, Items Nearing Expiry, Stock Movements, Physical Stock Count, Waste & Damage. No horizontal scroll. Screenshots in scratchpad `shots/phone-*`. |
| 27 | Desktop topnav hover dropdowns | PASS | Restaurant portal: all 5 groups open a dropdown on hover with correct links; inventory portal: 2 groups. |

### C2 — Public pages

| # | Check | Result | Evidence |
|---|---|---|---|
| 28 | `/roma-pos.html` EN | PASS | "Start free for 6 months ... 6 months free, no credit card. Then 49 SAR / month (249 EGP in Egypt, £29 in the UK)". |
| 29 | `/roma-pos.html` AR | PASS | "6 شهور مجانًا ... بعدها 49 ريال شهريًا (249 جنيه في مصر، و29 جنيه إسترليني في المملكة المتحدة)". RTL set. |
| 30 | Home page cards | PASS | 6 cards: RomaERP, Roma POS, Roma Accounting, Roma HR, Roma AI, Roma Tools. |
| 31 | `/roma-accounting.html` | PASS | Free, one branch and two users, no trial period, "Roma Accounting" (no "Books"). |
| 32 | `/roma-erp.html` free strip | PARTIAL | Text present: "Accounting: free for good (2 users and 1 branch) · HR: free for 6 months (1 user and 10 employees) · POS: free for 6 months (1 branch and 1 cashier)". Problems: title says "Roma Books" (should be Roma Accounting); POS limit says "1 cashier" while roma-pos.html says "one branch and two users (you and a cashier)". |
| 33 | `/agents.html` | PASS | 20% first year / 15% years 2–5 / 10% from year 6; paid by InstaPay in Egypt, bank transfer elsewhere. |
| 34 | AR/EN toggle (home, roma-pos, roma-accounting, agents, start-trial, app pages in AR) | PASS | dir switches to rtl, lots of Arabic, no raw translation keys on any page checked (regex scan for `a.b.c` patterns on 5 public pages and 6 app pages). The `/start-trial` language button is clipped off-screen at 1280 px wide in the browser (a normal Playwright click timed out "element is outside of the viewport"); it only worked via a script click. Worth a visual check. |
| 35 | Light/dark | PARTIAL | App with `theme=dark`: dark background (rgb 12,21,18) on all 6 pages checked. Public pages have no toggle; with the browser set to dark, `/` and `/agents.html` go dark but `/roma-pos.html` stays light (body background rgb 246,244,238). `/` dark: body text colour computed as black (rgb 0,0,0) on a dark background — screenshot `shots/dark_.png` should be checked by eye. |

## Console errors and API responses ≥ 400 seen

| Where | Error |
|---|---|
| Home `/` (owner of POS company) | `403 GET /api/journalentries/trial-balance`, `403 GET /api/employees` (+ matching console "Failed to load resource" errors). The dashboard asks for data the plan does not include. |
| `/restaurant/pos` | `403 GET /api/employees/me`, `403 POST /api/employees/me` (x2 each, owner and cashier). Message: "This feature is not part of your plan." |
| Limit tests (intended) | `400 POST /api/users`, `400 POST /api/users/pos-cashier`, `400 POST /api/warehouses` (Arabic limit messages). |
| Other pages checked (my-subscription, restaurant setup/menu/tables/purchase-receiving, portals, public pages) | none |

## NOT TESTED / could only be done through the API

- The POS screen itself (tap items, note, discount, pay, shift open/close dialogs, variance screen) — blocked by FAIL #8; done via API as the PIN cashier instead.
- Kitchen Display screen with a live open order.
- Physical stock count screen, low-stock/reorder screens, stock reports (API only).
- Restaurant setup wizard buttons (menu import dialog, add tables, add cashier) — same actions done via API.
- Test of Mini/Essential purchase flows and "no purchasable extras on Mini" (no paid plan was bought).
- Free-period banner in the last 30 days (company has 182 days left).
- Light/dark on every page; only 3 public pages and 6 app pages checked.
- Email, printing, payments — deliberately skipped.

## Priority list for the owner

1. **Blocker:** free Roma POS cannot open the POS screen because `/employees/me` is blocked by the PosOnly scope (HR area). Needs an exception for `employees/me` (and the employee link used by cashier shifts) for PosOnly.
2. Remove "Roma Books" from the `/roma-erp.html` free strip.
3. Make the POS limit text consistent (1 cashier vs. two users) between roma-erp.html and roma-pos.html.
4. My Subscription for a free POS company: Arabic plan name in EN UI, Accounting-style intro, "upgrade below" with no plans listed.
5. Dashboard of a POS-only company: stop calling `trial-balance` / `employees` (two 403 console errors on the home page) and hide accounting widgets.
6. Signup takes more than 12 s on the UI; `/start-trial` language button off-screen on desktop; `/roma-pos.html` ignores dark mode.
