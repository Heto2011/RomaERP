# Live check report — romagroup.app — 2026-12-09

Read-only check with Playwright Chromium. No login, no sign-up, no form submitted, no code changed.

## PASS
1. **/agents.html**
   - Three commission cards: 20% (first year / السنة الأولى), 15% (years two to five / من السنة التانية للخامسة), 10% (from year six / من السنة السادسة). Seen in both English and Arabic.
   - Example text (AR): "…وبتتصرف بـ InstaPay لو إنت في مصر، وبتحويل بنكي لو في أي دولة تانية." EN: "paid by InstaPay if you are in Egypt, or by bank transfer in any other country."
   - "أول سنتين" and "من السنة التالتة" do not appear (checked in the AR and EN views).
   - No console errors in either language.
   - Footer links: /terms.html -> 200, /privacy.html -> 200.
2. **/roma-erp.html** (switched to Arabic with the "عربي" button, opened the FAQ "نشاطي مش مطعم، هينفع معايا؟")
   - Contains "ابعتلنا اسم نشاطك وطبيعة شركتك", "الضبط على نشاطك لمشتركي الباقات", "ابعتلنا طلبك ونتفق معاك على التفاصيل".
   - Does NOT contain "ببلاش".
   - Prices 99 / 199 / 399 shown (e.g. "99 ريال شهريًا"), with 149 / 249 / 499 crossed out, in SAR.
3. **/** and **/roma-group.html**: HTTP 200, no console errors, the only `<img>` (/roma-logo.png) has naturalWidth 256.
4. **/icons/**: all 16 files in frontend/public/icons (roma / inventory / people / restaurant, in 192, 512, apple-touch and maskable-512) return 200 on the live site. The home page references /icons/roma-apple-touch.png (200). The bare directory /icons/ returns 403, which is expected.

## FAIL / issues found
- **/roma-erp.html console error:** `GET /api/marketing/reviews?product=ERP,POS,Books` returns **500**. Confirmed with curl. This is the only error found. The page still renders.
- **/roma-erp.html QR image:** the `<img>` loading `api.qrserver.com` (a third-party QR service) shows naturalWidth 0. From this sandbox the host is unreachable (curl status 000), so this is probably an environment limit and not a site bug. Please check it from a normal browser.

## Could NOT check
- Real-user behaviour after login (by instruction).
- The QR image, for the reason above (sandbox cannot reach api.qrserver.com).
- The cause of the reviews API 500 (server-side, no access to logs).
- Pages other than the four named above.

Notes: the agents and pricing pages open in English first, and the Arabic view is reached through the toggle button.
