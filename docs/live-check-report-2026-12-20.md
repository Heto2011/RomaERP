# Live check report — https://romagroup.app — 2026-12-20

Read-only check (curl + Playwright chromium). No login, sign-up, form submission or code change.

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 1 | GET /api/health | PASS | 200, body `{"status":"ok"}` |
| 2 | /roma-hr.html pricing | PASS | EN: "Roma HR plan 49 SAR / month"; AR (language button): "باقة روما إتش آر 49 ريال / شهريًا". No "99", no "عرض المؤسسين", no "Founding" on the page. 6 months free: EN "Free for 6 months, up to 10 employees, no credit card"; AR "مجاني 6 شهور لحد 10 موظفين، من غير بطاقة بنكية". No console errors. |
| 3 | /roma-pos.html | PASS | EN: "6 months free, no credit card. Then 49 SAR / month (249 EGP in Egypt)"; AR: "6 شهور مجانًا ... بعدها 49 ريال شهريًا (249 جنيه في مصر)". |
| 4 | / product cards | PASS (with note) | 6 cards: ERP, POS, Accounting, HR, AI, Tools. Links: roma-erp.html, roma-pos.html, roma-accounting.html, roma-hr.html, roma-ai.html all return 200. The Tools card links to https://tools.romagroup.app, which the sandbox proxy blocked (HTTP 403 on connect), so it was not verified. It is not one of the 5 pages in the check. |
| 5 | /roma-accounting.html | PASS | 200, title "Roma Accounting — simple accounting, invoices and reports" |
| 6 | /roma-erp.html FAQ / free strip | PASS (note) | EN: "Accounting: free for good (2 users and 1 branch) · HR: free for 6 months (1 user and 10 employees) · POS: free for 6 months (1 branch and 1 cashier)". AR: "المحاسبة: مجانية للأبد ... الموارد البشرية: مجانية 6 شهور ... الكاشير: مجاني 6 شهور". Same text appears twice in the page text (strip + FAQ, not separately labelled). Console errors: none (EN and AR). Note: the ERP plans table still shows a "Founding offer — first 15 customers (3 months)" label. That is the ERP page, outside check 2, which covers HR only. |
| 7 | GET /api/marketing/reviews?product=HR | PASS | 200 |
| 8 | GET /api/my-subscription/free-expiry (no login) | PASS | 400 (not 500) |
| 9 | /start-trial?product=pos / hr / books | PASS | 200 / 200 / 200 |

## Summary
All 9 checks PASS. Open items: tools.romagroup.app not reachable from the check sandbox (not verified), and the ERP page still carries a "Founding offer" label in its plans section.
