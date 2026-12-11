# Live check report — romagroup.app (2026-12-11)

Read-only check. No login, no forms submitted, no code changed.

| # | Check | Result |
|---|-------|--------|
| 1 | `GET /api/marketing/reviews?product=ERP,POS,Books` (x2) | **PASS** — 200, `{"count":0,"average":0,"items":[]}`. `Cache-Control: public,max-age=300` on both. 1st call had no `Age`; 2nd had `Age: 0` (a cache layer is present and serving). |
| 2a | `?product=HR` | **PASS** — 200, `{"count":0,"average":0,"items":[]}`, `Cache-Control: public,max-age=300` |
| 2b | no `product` param | **PASS** — 200, `{"count":0,"average":0,"items":[]}`, `Cache-Control: public,max-age=300` |
| 3 | `/roma-erp.html`, click "عربي", wait 3s | **PASS** — page 200; button found and clicked; reviews call `200 /api/marketing/reviews?product=ERP%2CPOS%2CBooks`; no 500; 0 console errors; 0 failed requests / HTTP >=400 |
| 4 | `/roma-hr.html` | **PASS** — page 200; reviews call `200 /api/marketing/reviews?product=HR`; 0 console errors; 0 failed requests / HTTP >=400 |
| 5 | `GET /api/health` | **PASS** — 200, `{"status":"ok"}` |

Notes: reviews endpoint returns no reviews yet (count 0), which is valid.
