# Live check report 2 — romagroup.app (after deploy #282) — 2026-12-04

## ملخص (مصري)
- اتعملت شركتين تجريبيتين على الموقع الحي، والاتنين نجحوا في التسجيل.
- عرض الترقية (`upgrade-offer`) طلع صح للاتنين: show=true، SAR، باقة essential (3 فروع / 10 مستخدمين / 99 بدل 149) وباقة business (7 / 25 / 199 بدل 249)، والعرض الافتتاحي شغال.
- كارت الترقية ظاهر في الصفحة الرئيسية (HR على /people، وPOS على /) وفيه السطر الأحمر «وصلت للحد المجاني»، ومش ظاهر في الصفحات الداخلية.
- ملحوظة: الكارت بيظهر بالإنجليزي لو لغة المتصفح إنجليزي (الاختبار الأول من غير `lang=ar` ما لقاش النص العربي). بعد ضبط `lang=ar` كله تمام.
- الشركتين دول تجريبيتين (throwaway) والمالك يقدر يمسحهم من كونسول النظام.

## Results
| Check | Company A (HR free) | Company B (POS free) |
|---|---|---|
| Company code | `qa-roma-test-1204b` | `qa-roma-test-pos-1204b` |
| ProductScope | 2 (PeopleOnly) | 4 (PosOnly) |
| Signup | PASS (HTTP 200) | PASS (HTTP 200) |
| upgrade-offer show / currency | PASS true / SAR | PASS true / SAR |
| essential 3/10, 99 (list 149), launch | PASS | PASS |
| business 7/25, 199 (list 249), launch | PASS | PASS |
| reachedLimits | users 1/1 | branches 1/1 |
| my-subscription | planCode `hrfree`, status 1 | planCode `pos`, status 1 |
| Home note (role=note, 'تقدر تشغّل كل الأدوات مع بعض') visible | PASS (/people) | PASS (/) |
| Red limit line 'وصلت للحد المجاني' visible | PASS | PASS |
| Card hidden on inner pages | PASS (/people/calendar) | PASS (/sales/customers) |

## Notes
- Failed: nothing.
- POS reachedLimits showed only branches 1/1 (users 1 of 2 is below its limit), consistent with POS free allowing 1 branch and 2 users.
- Viewport 390x800; UI check run with `localStorage.lang = "ar"`. With an English browser locale the card renders in English (expected i18n behavior).
- Screenshots were kept in the session scratchpad only (not committed).
- Both companies are throwaway test data; the owner can delete them from the system console.
