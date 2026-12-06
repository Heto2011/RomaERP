# Live check report 4 — 2026-12-06 (deploy #283)

## ملخص (مصري)
- عملت شركة تجريبية جديدة (كود الشركة: `qa-roma-test-1206d`، PeopleOnly / HR مجاني).
- الشركة دي تجريبية مؤقتة وهتتشال تلقائياً بقاعدة عدم النشاط (15 يوم).
- `/people` على موبايل 390x800: مفيش ولا 4xx ومفيش console errors (الـ 400 القديمة على `/employee-requests/mine` و`/my-leave-balance` اتصلحت).
- الرصيد ظاهر رقم (21 يوم) مش "…".
- مفيش ملاحظة "ملف موظف" ظاهرة، فزرار إنشاء الملف مكانش موجود ومتجربش (الأدمن عنده ملف بالفعل أو الملاحظة مش بتظهر).
- فيه `.alert-error` أحمر ظاهر: "وصلت للحد المجاني: 1 من 1 مستخدمين." (حد الباقة المجانية، محتاج قرار هل ده المفروض يظهر لأدمن لوحده).
- شريط الموبايل السفلي ظاهر.
- اللغة: الزرار تحت "المزيد" غيّر لـ EN، وبعد reload فضلت `en` (`localStorage.lang` = en، dir=ltr). الحفظ شغال.

## Technical (English)
| Check | Result |
|---|---|
| Signup `POST /api/trial/signup` (Country=2, ProductScope=2) | 200, company code `qa-roma-test-1206d` |
| (a) 4xx responses on /people after 4 s | none; console errors: none |
| (b) `.alert-error` visible | YES — text "وصلت للحد المجاني: 1 من 1 مستخدمين." (free-plan user limit banner) |
| (c) note with 'ملف موظف' visible | NO (no matching text on page) |
| (d) `.people-bottom-nav` visible | YES (tabs: لوحة التحكم / أنا / الموظفون / الرواتب / المزيد) |
| Step 3: create-profile click | NOT RUN — no such button present; dashboard already showed leave balance 21 (number, not '…'); no 4xx |
| Step 4: language toggle | `localStorage.lang` ar → en after click; still `en` (html lang=en, dir=ltr) after reload — persists |

The test company is throwaway and will be removed by the 15-day inactivity rule.
