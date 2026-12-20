import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { useLanguage } from "../i18n/LanguageContext";
import { MySubscriptionApi, type FreeExpiry } from "../api/services";

/** The free Roma HR / Roma POS period: a note for the company owner in the last 30 days, and a firm one once it has ended
 *  (read-only for two weeks, then locked). Shown inside the system only. Data is never deleted, and it comes back when the company subscribes. */
export default function FreeExpiryBanner() {
  const { user } = useAuth();
  const { lang } = useLanguage();
  const [info, setInfo] = useState<FreeExpiry | null>(null);
  const isOwner = user?.roles.includes("Admin") ?? false;

  useEffect(() => {
    if (!isOwner) return;
    let cancelled = false;
    MySubscriptionApi.getFreeExpiry().then((r) => { if (!cancelled) setInfo(r.data); }).catch(() => { /* a note must never get in the way */ });
    return () => { cancelled = true; };
  }, [isOwner]);

  if (!info || info.phase === "None") return null;
  if (info.phase === "Free" && info.daysLeft > 30) return null;
  const ar = lang === "ar";
  const date = (iso: string) => new Date(iso).toLocaleDateString(ar ? "ar-EG" : "en-GB", { day: "numeric", month: "long", year: "numeric" });
  const ended = info.phase !== "Free";
  const text = info.phase === "Free"
    ? (ar ? `نسختك المجانية بتخلص بعد ${info.daysLeft} يوم (${date(info.endsAtUtc)}). اشترك قبلها عشان تكمّل من غير توقف. بياناتك محفوظة في كل الأحوال.`
          : `Your free period ends in ${info.daysLeft} day${info.daysLeft === 1 ? "" : "s"} (${date(info.endsAtUtc)}). Subscribe before then to carry on without a break. Your data is kept either way.`)
    : info.phase === "ReadOnly"
      ? (ar ? `انتهت النسخة المجانية. الحساب للقراءة فقط لحد ${date(info.readOnlyUntilUtc)} (تشوف بياناتك وتطبعها)، وبعدها بيتقفل. بياناتك محفوظة وبترجع شغالة فور الاشتراك.`
            : `Your free period has ended. The account is read-only until ${date(info.readOnlyUntilUtc)} (you can view and print your data), then it locks. Your data is kept and everything returns as soon as you subscribe.`)
      : (ar ? "الحساب متوقف بعد انتهاء النسخة المجانية. بياناتك محفوظة وبترجع شغالة فور الاشتراك."
            : "The account is paused after the free period. Your data is kept and everything returns as soon as you subscribe.");
  return (
    <div className={ended ? "alert-error" : "card"} role="note" style={{ marginBottom: 16, padding: "12px 16px", display: "flex", gap: 12, alignItems: "center", flexWrap: "wrap", justifyContent: "space-between" }}>
      <span>{text}</span>
      <Link className="btn btn-sm" to="/my-subscription">{ar ? "اشترك دلوقتي" : "Subscribe now"}</Link>
    </div>
  );
}
