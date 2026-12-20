import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { useLanguage } from "../i18n/LanguageContext";
import { ProductScope } from "../api/types";
import { MySubscriptionApi, type UpgradeOffer } from "../api/services";

const STORE = "roma.upgradeHint.dismissedAt";
/** After the owner closes the note it stays away for this many days (a week to begin with; shorten it later if it works). */
const SNOOZE_DAYS = 7;
const SNOOZE_MS = SNOOZE_DAYS * 24 * 60 * 60 * 1000;
const SNOOZE_LIMIT_MS = 24 * 60 * 60 * 1000;
/** The note lives on each product's home page only, so it never sits above the screens people work in. */
const HOME_PATHS = ["/", "/people", "/restaurant-portal", "/inventory-portal"];
const unitAr: Record<string, string> = { SAR: "ريال", AED: "درهم", QAR: "ريال قطري", KWD: "دينار كويتي", BHD: "دينار بحريني", OMR: "ريال عماني", EGP: "جنيه", GBP: "جنيه إسترليني" };
const planName: Record<string, string> = { mini: "Mini", essential: "Essential", business: "Business", professional: "Professional" };

/// A short note for the owner of a company on one of the free single products (Books, POS or HR): the same tools run together in one company with
/// more branches and users, and what that costs here. Shown to the Admin only, can be closed, and comes back after a week.
export default function UpgradeHint() {
  const { user } = useAuth();
  const { lang } = useLanguage();
  const { pathname } = useLocation();
  const onHome = HOME_PATHS.includes(pathname.replace(/\/+$/, "") || "/");
  const [offer, setOffer] = useState<UpgradeOffer | null>(null);
  const [closedAt] = useState(() => { try { return Number(localStorage.getItem(STORE) ?? 0); } catch { return 0; } });
  const [justClosed, setJustClosed] = useState(false);
  const isOwner = user?.roles.includes("Admin") ?? false;
  const single = user && user.productScope !== ProductScope.Full && onHome;

  useEffect(() => {
    if (!isOwner || !single) return;
    let cancelled = false;
    MySubscriptionApi.getUpgradeOffer().then((r) => { if (!cancelled) setOffer(r.data); }).catch(() => { /* a hint must never get in the way */ });
    return () => { cancelled = true; };
  }, [isOwner, single]);

  if (!offer?.show || justClosed || !onHome) return null;
  // Reaching a limit of the free plan brings the note back after a day, instead of the usual week.
  const reached = offer.reachedLimits ?? [];
  const snooze = reached.length > 0 ? SNOOZE_LIMIT_MS : SNOOZE_MS;
  if (closedAt > 0 && Date.now() - closedAt < snooze) return null;
  const ar = lang === "ar";
  const unit = ar ? (unitAr[offer.currency] ?? offer.currency) : offer.currency;
  const money = (n: number) => n.toLocaleString("en-US", { maximumFractionDigits: 2 });
  function close() { try { localStorage.setItem(STORE, String(Date.now())); } catch { /* ignore */ } setJustClosed(true); }

  return (
    <div className="card" style={{ marginBottom: 16, position: "relative", padding: "14px 44px 14px 16px" }} role="note">
      <button type="button" onClick={close} aria-label={ar ? "إغلاق" : "Close"} title={ar ? "إغلاق" : "Close"}
        style={{ position: "absolute", top: 8, [ar ? "left" : "right"]: 10, background: "none", border: 0, fontSize: 18, cursor: "pointer", color: "inherit" }}>×</button>
      {reached.length > 0 && (
        <div className="alert-error" style={{ marginBottom: 8, fontSize: 13 }}>
          {reached.map((l) => {
            const name = ar ? { employees: "موظفين", users: "مستخدمين", branches: "فروع" }[l.kind] : l.kind;
            return <div key={l.kind}>{ar ? `وصلت للحد المجاني: ${l.used} من ${l.limit} ${name}.` : `You have reached the free limit: ${l.used} of ${l.limit} ${name}.`}</div>;
          })}
        </div>
      )}
      <strong>{ar ? "تقدر تشغّل كل الأدوات مع بعض في شركة واحدة" : "Run all the tools together in one company"}</strong>
      <div className="text-muted" style={{ fontSize: 13, marginTop: 4 }}>
        {ar
          ? "المحاسبة والمبيعات والمشتريات والمخزون والمطعم والموارد البشرية والمساعد الذكي مربوطين ببعض، وبيانات واحدة من غير إدخال مرتين."
          : "Accounting, sales, purchasing, inventory, restaurant, HR and the AI assistant are connected, with one set of data and no double entry."}
      </div>
      {offer.standalone && (
        <div style={{ marginTop: 10, fontSize: 13 }}>
          {ar
            ? `نسخة منتجك المدفوعة: ${money(offer.standalone.price)} ${unitAr[offer.standalone.currency] ?? offer.standalone.currency} شهريًا${offer.standalone.includedEmployees ? ` لحد ${offer.standalone.includedEmployees} موظف` : ` لحد ${offer.standalone.includedUsers} مستخدمين`}.`
            : `The paid version of your product: ${money(offer.standalone.price)} ${offer.standalone.currency} / month${offer.standalone.includedEmployees ? `, up to ${offer.standalone.includedEmployees} employees` : `, up to ${offer.standalone.includedUsers} users`}.`}
        </div>
      )}
      <div style={{ display: "flex", gap: 10, flexWrap: "wrap", marginTop: 10 }}>
        {offer.plans.map((p) => (
          <div key={p.planCode} style={{ border: "1px solid var(--color-border)", borderRadius: 10, padding: "8px 12px", fontSize: 13 }}>
            <strong>{planName[p.planCode] ?? p.planCode}</strong>
            <div>{ar ? `لحد ${p.includedBranches} ${p.includedBranches === 1 ? "فرع" : "فروع"} و${p.includedUsers} مستخدمين` : `Up to ${p.includedBranches} branch${p.includedBranches === 1 ? "" : "es"} and ${p.includedUsers} users`}</div>
            <div>
              {p.listPrice != null && <span style={{ textDecoration: "line-through", opacity: 0.6, marginInlineEnd: 6 }}>{money(p.listPrice)}</span>}
              <strong>{money(p.price)}</strong> {unit} {ar ? "شهرياً" : "/ month"}
            </div>
            {p.launchOffer && <div className="text-muted" style={{ fontSize: 12 }}>{ar ? "سعر الانطلاق لأول 3 شهور" : "Launch price for the first 3 months"}</div>}
          </div>
        ))}
      </div>
      <div style={{ marginTop: 10 }}>
        <Link className="btn btn-sm" to="/my-subscription">{ar ? "شوف الباقات" : "See the plans"}</Link>
      </div>
    </div>
  );
}
