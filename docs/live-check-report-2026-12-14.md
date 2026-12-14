# Live check report — romagroup.app (2026-12-14)

Read-only check. No login, no forms, no system key, no code changes.

| # | Check | Expected | Result |
|---|-------|----------|--------|
| 1 | GET /api/health | 200 | **PASS** — 200, body `{"status":"ok"}` |
| 2 | GET /api/system/subscriptions/capacity (no key) | 401 or 503 | **PASS** — 401, body `{"error":"مفتاح النظام غير صحيح."}` |
| 3 | GET /api/marketing/reviews?product=ERP | 200 | **PASS** — 200, body `{"count":0,"average":0,"items":[]}` |
| 4 | Playwright: `/`, `/agents.html`, `/roma-erp.html` | no errors | **PASS** — all 200; no console errors; no HTTP >= 400 responses |
| 5 | GET /system/subscriptions (app shell) | 200 HTML | **PASS** — 200, `content-type: text/html`, 1019 bytes, begins `<!doctype html><html lang="en" dir="ltr">...` |

Overall: all 5 checks PASS.
