# Live check report — romagroup.app — 2026-12-04

## الخلاصة (مصري)
- ✅ الصفحات الثابتة سليمة: الأسعار والعروض صح، agents.html فيه support@ ومفيهوش wa.me، roma-group.html فيه privacy.html.
- ✅ إنشاء الشركتين التجريبيتين نجح (HTTP 200).
- ❌ كارت الترقية **مش ظاهر**: `GET /api/my-subscription/upgrade-offer` رجّع `show=false` و`plans=[]` و`reachedLimits=null` للشركتين (HR-only و POS-only). المتوقع كان show=true وباقتين (essential 99/149، business 199/249).
  السبب الأقرب: الـ endpoint رجّع الرد المبكر (الاشتراك مش على خطة مجانية HR/POS بالكود المتوقع)، أو النسخة المنشورة مش آخر نسخة. محتاج فحص: كود الخطة اللي بتتسجّل بيها الشركات دي في جدول الاشتراكات.
- ❌ بالتالي الكارت (role="note") مش ظاهر في الصفحة الرئيسية في الموبايل، ومش ظاهر كمان في الصفحات الداخلية (ده المتوقع للصفحات الداخلية).

## Technical results
1. Static pages (roma-erp.html): Essential base 99 / listPrice 149; Business 199 / 249; Professional 399 / 499 — PASS. No `listPrice: 499` on Essential — PASS. `includeAllModules` (ar + en) says e-invoicing is switched on with the customer's own credentials — PASS.
   agents.html: 0 `wa.me`, contains support@romagroup.app — PASS. roma-group.html: contains privacy.html — PASS.
2. Unauthenticated `/api/my-subscription/upgrade-offer`: without `X-Company-Code` -> 400 (tenant middleware, "company code required"); with an unknown code -> 404 (unknown tenant). Neither is the expected 401 — the check as specified could not be satisfied without a valid tenant; not confirmed as a bug.
3. Signup: `POST /api/trial/signup` — enums are serialized as numbers (string names rejected with 400). Country=2 (SaudiArabia), ProductScope=2 (PeopleOnly) / 4 (PosOnly) — HTTP 200 for both.
4. HR-only company `qa-roma-test-1204`: upgrade-offer = `{"show":false,"currency":"SAR","plans":[],"reachedLimits":null}` — FAIL vs expectation (show=true, essential 3/10/99/149, business 7/25/199/249, users 1/1 limit).
5. POS-only company `qa-roma-test-pos-1204`: same response — FAIL.
6. Playwright (390x800, localStorage token/companyCode/user): upgrade card not present on home (HR scope lands on /people; POS scope on /) — FAIL (consistent with show=false). Not shown on inner pages (/people/calendar, /assistant/chat) — as expected. Screenshots kept in the session scratchpad only.

## Test companies
- `qa-roma-test-1204` (PeopleOnly)
- `qa-roma-test-pos-1204` (PosOnly)

The test companies are throwaway and the owner can delete them from the system console.
