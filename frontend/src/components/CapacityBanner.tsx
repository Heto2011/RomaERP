import { useEffect, useState } from "react";
import { SubscriptionsApi } from "../api/services";
import { getErrorMessage } from "../api/client";

/** Shows the platform owner how many companies are really in use against what the server can carry,
 *  so the server is raised before customers feel it. Numbers come from the local load test. */
export default function CapacityBanner({ systemKey }: { systemKey: string }) {
  const [data, setData] = useState<{ totalCompanies: number; activeCompanies: number; comfortableUpTo: number; raiseServerAt: number; hardCeiling: number } | null>(null);

  const [failed, setFailed] = useState<string | null>(null);

  useEffect(() => {
    if (!systemKey) return;
    let cancelled = false;
    const timer = setTimeout(() => { // wait until the key has stopped changing, so a half-typed key is not tried
      SubscriptionsApi.capacity(systemKey)
        .then((r) => { if (!cancelled) { setData(r.data); setFailed(null); } })
        .catch((err) => { if (!cancelled) { setData(null); setFailed(getErrorMessage(err)); } });
    }, 600);
    return () => { cancelled = true; clearTimeout(timer); };
  }, [systemKey]);

  if (!data && failed) {
    return <div className="card" role="status" style={{ marginTop: 16, borderInlineStart: "4px solid #d68910" }}><strong>سعة السيرفر:</strong> مقدرتش أحمّلها ({failed}).</div>;
  }
  if (!data) return null;
  const { activeCompanies: n, totalCompanies, comfortableUpTo, raiseServerAt } = data;
  const level = n >= raiseServerAt ? "red" : n >= comfortableUpTo ? "orange" : "ok";
  const color = level === "red" ? "#c0392b" : level === "orange" ? "#d68910" : "#1e8449";
  const message =
    level === "red" ? `الشركات النشطة وصلت ${n}. ارفع السيرفر لـ 4 جيجا دلوقتي قبل ما العملاء يحسوا ببطء.`
    : level === "orange" ? `الشركات النشطة ${n}، قربنا من حد ${raiseServerAt}. جهّز رفع السيرفر لـ 4 جيجا.`
    : `الشركات النشطة ${n}، والسيرفر الحالي مريح لحد ${comfortableUpTo}.`;
  return (
    <div className="card" role="status" style={{ marginTop: 16, borderInlineStart: `4px solid ${color}` }}>
      <strong style={{ color }}>سعة السيرفر:</strong> {message}
      <span className="text-muted" style={{ marginInlineStart: 8, fontSize: 13 }}>(إجمالي المسجلة: {totalCompanies}. «نشطة» = دخلت وعملت بيانات في آخر 7 أيام)</span>
    </div>
  );
}
