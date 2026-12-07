# Live check report 6 — 2026-12-07 (after deploy #284, https://romagroup.app)

## ملخص (مصري)
- الشركات التجريبية التلاتة اتعملت بنجاح: HR مجانية، POS مجانية، وشركة Full.
- عرض الترقية (upgrade-offer) للـ HR والـ POS: `show=true`، باقة essential بـ 99 (بدل 149) وbusiness بـ 199 (بدل 249)، و`reachedLimits` فاضية `[]` في الاتنين — زي المتوقع.
- شركة Full على الموبايل (390x800): زرار "أنشئ ملفي كموظف" ظاهر، اتداس عليه، الملاحظة اختفت، ورصيد الإجازة بيظهر رقم (21 يوم متبقي) مش "…".
- مفيش أي 4xx بعد الضغط على الزرار. في الأول (أثناء تحميل /people) ظهر 404 مرتين على `GET /api/employees/me` (متوقع قبل إنشاء ملف الموظف).
- الصفحة الرئيسية `/`: مفيش `.alert-error` ظاهر.
- الشركات دي تجريبية (throwaway) وهتتشال تلقائيًا بقاعدة عدم النشاط 15 يوم.

## Technical (English)
Company codes (throwaway; will be removed by the 15-day inactivity rule):
- HR (ProductScope=2): `qa-roma-test-1207f`
- POS (ProductScope=4): `qa-roma-test-pos-1207f`
- Full (ProductScope=1): `qa-roma-full-1207f`

A) `GET /api/my-subscription/upgrade-offer` (HTTP 200 for both HR and POS)
- show=true, currency=SAR
- essential: branches 3, users 10, price 99, listPrice 149
- business: branches 7, users 25, price 199, listPrice 249
- reachedLimits: `[]` for both (as expected)

B) Full company, Playwright chromium 390x800, lang=ar
- `/people` load (4 s): only 4xx = `GET /api/employees/me` 404 (x2) with matching console errors (pre-click).
- Note button 'أنشئ ملفي كموظف': visible = true; clicked, waited 3 s.
- After click: note disappeared = yes; leave balance shows a number ("21 يوم متبقي"), no '…' in page text; 4xx after click = none.
- `/`: `.alert-error` count 0, not visible (OK).

The three companies are throwaway test companies and will be removed by the 15-day inactivity rule.
