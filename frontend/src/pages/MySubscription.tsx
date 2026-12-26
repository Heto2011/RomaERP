import { useEffect, useState } from "react";
import { MySubscriptionApi, type ExtrasInfo, type FreeExpiry, type StandalonePlan } from "../api/services";
import type { FreePlanUsage } from "../api/types";
import { IconCopy, IconCheck } from "../components/icons";
import { ProductScope, type TenantSubscription, type SubscriptionInvoice, type BankTransferInfo } from "../api/types";
import { useAuth } from "../context/AuthContext";
import { getErrorMessage } from "../api/client";
import { useLanguage } from "../i18n/LanguageContext";

/** The plan name in English for the English screen (the server sends the Arabic name). */
const PLAN_NAME_EN: Record<string, string> = {
  books: "Roma Accounting (free)", hrfree: "Roma HR (free)", pos: "Roma POS (free)", people: "Roma HR", posplus: "Roma POS",
  mini: "Mini", essential: "Essential", business: "Business", professional: "Professional", enterprise: "Enterprise",
};

const SUBSCRIPTION_STATUS_KEY: Record<number, string> = {
  0: "statusTrialing",
  1: "statusActive",
  2: "statusPastDue",
  3: "statusSuspended",
  4: "statusCancelled",
};

const INVOICE_STATUS_KEY: Record<number, string> = {
  0: "invoicePending",
  1: "invoicePaid",
  2: "invoiceFailed",
  3: "invoiceCancelled",
};

export default function MySubscriptionPage() {
  const { t, lang } = useLanguage();
  const { user } = useAuth();
  // Roma HR is billed per active employee and has no branches, so that row is hidden for it.
  const peopleOnly = user?.productScope === ProductScope.PeopleOnly;
  const [subscription, setSubscription] = useState<TenantSubscription | null>(null);
  const [invoices, setInvoices] = useState<SubscriptionInvoice[]>([]);
  const [bankInfo, setBankInfo] = useState<BankTransferInfo | null>(null);
  const [cardOptions, setCardOptions] = useState<{ enabled: boolean; plans: { planCode: string; monthly: boolean; annual: boolean }[] } | null>(null);
  const [cardPlan, setCardPlan] = useState("");
  const [cardAnnual, setCardAnnual] = useState(false);
  const [startingCheckout, setStartingCheckout] = useState(false);
  const [extras, setExtras] = useState<ExtrasInfo | null>(null);
  const [aiCredits, setAiCredits] = useState<number | null>(null);
  const [freePlan, setFreePlan] = useState<FreePlanUsage | null>(null);
  const [freeExpiry, setFreeExpiry] = useState<FreeExpiry | null>(null);
  const [standalone, setStandalone] = useState<StandalonePlan | null>(null);
  const [extrasBusy, setExtrasBusy] = useState(false);
  const [extrasMessage, setExtrasMessage] = useState<string | null>(null);
  const extrasPaid = typeof window !== "undefined" && new URLSearchParams(window.location.search).get("extras") === "1";
  const justPaid = typeof window !== "undefined" && new URLSearchParams(window.location.search).get("paid") === "1";
  // Egypt pays through InstaPay; every other country pays by card (payment gateway), never by bank details.
  const outsideEgypt = !!subscription && subscription.currency !== "EGP";
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const [reportingInvoice, setReportingInvoice] = useState<SubscriptionInvoice | null>(null);
  const [paymentReference, setPaymentReference] = useState("");
  const [note, setNote] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [copiedField, setCopiedField] = useState<string | null>(null);

  useEffect(() => {
    MySubscriptionApi.getAiCredits().then((r) => setAiCredits(r.data.balance)).catch(() => setAiCredits(null));
    MySubscriptionApi.getFreePlan().then((r) => setFreePlan(r.data)).catch(() => setFreePlan(null));
    MySubscriptionApi.getFreeExpiry().then((r) => setFreeExpiry(r.data && r.data.phase !== "None" ? r.data : null)).catch(() => setFreeExpiry(null));
    MySubscriptionApi.getUpgradeOffer().then((r) => setStandalone(r.data.standalone ?? null)).catch(() => setStandalone(null));
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function load() {
    setError(null);
    setLoading(true);
    try {
      const [subRes, invRes, bankRes] = await Promise.all([
        MySubscriptionApi.get(),
        MySubscriptionApi.getInvoices(),
        MySubscriptionApi.getBankTransferInfo(),
      ]);
      setSubscription(subRes.data);
      setInvoices(invRes.data);
      setBankInfo(bankRes.data);
      try {
        const card = await MySubscriptionApi.getCardPaymentOptions();
        setCardOptions(card.data);
        setCardPlan((current) => current || card.data.plans.find((p) => p.planCode === subRes.data.planCode)?.planCode || card.data.plans[0]?.planCode || "");
      } catch {
        setCardOptions(null);
      }
      try {
        const ex = await MySubscriptionApi.getExtras();
        setExtras(ex.data.enabled ? ex.data : null);
      } catch {
        setExtras(null);
      }
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  }

  async function openInvoicePdf(invoiceId: string) {
    setError(null);
    try {
      const res = await MySubscriptionApi.downloadInvoicePdf(invoiceId, lang);
      const url = URL.createObjectURL(new Blob([res.data], { type: "application/pdf" }));
      window.open(url, "_blank");
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (err) {
      setError(getErrorMessage(err));
    }
  }

  function startReport(invoice: SubscriptionInvoice) {
    setReportingInvoice(invoice);
    setPaymentReference("");
    setNote("");
    setSuccessMessage(null);
    setError(null);
  }

  async function submitReport(e: React.FormEvent) {
    e.preventDefault();
    if (!reportingInvoice) return;
    setSubmitting(true);
    setError(null);
    try {
      const res = await MySubscriptionApi.reportPayment(reportingInvoice.id, paymentReference || null, note || null);
      setSuccessMessage(t.mySubscription.reportSuccess(res.data.ticketNumber));
      setReportingInvoice(null);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  }

  // "4 of 3 included — 1 extra × 15 SAR = 15 SAR / month": where the customer stands against the plan's limit.
  function usageCell(current: number, included: number | null, extraPrice: number, currency: string) {
    if (included === null) return <>{current} <span className="text-muted">({t.mySubscription.unlimited})</span></>;
    const extra = Math.max(0, current - included);
    return (
      <>
        {current} <span className="text-muted">/ {included} {t.mySubscription.included}</span>
        {extra > 0 && extraPrice > 0 && (
          <div className="text-danger" style={{ fontSize: 12 }}>
            {extra} {t.mySubscription.extra} × {extraPrice.toLocaleString()} = {(extra * extraPrice).toLocaleString()} {currency} {t.mySubscription.perMonth}
          </div>
        )}
        {extra === 0 && extraPrice > 0 && (
          <div className="text-muted" style={{ fontSize: 12 }}>
            {t.mySubscription.eachExtra}: {extraPrice.toLocaleString()} {currency} {t.mySubscription.perMonth}
          </div>
        )}
      </>
    );
  }

  const copyButton = (field: string, value: string) => (
    <button className="btn btn-secondary btn-sm" type="button" title={t.mySubscription.copy} aria-label={t.mySubscription.copy}
      style={{ display: "inline-flex", alignItems: "center", gap: 4 }} onClick={() => copy(field, value)}>
      {copiedField === field ? <><IconCheck /><span>{t.mySubscription.copied}</span></> : <IconCopy />}
    </button>
  );

  function copy(field: string, value: string) {
    navigator.clipboard?.writeText(value).then(() => {
      setCopiedField(field);
      setTimeout(() => setCopiedField(null), 1500);
    });
  }

  async function startCardCheckout() {
    setError(null);
    setStartingCheckout(true);
    try {
      const res = await MySubscriptionApi.startCheckout(cardPlan, cardAnnual);
      window.location.href = res.data.url;
    } catch (err) {
      setError(getErrorMessage(err));
      setStartingCheckout(false);
    }
  }

  async function changeExtra(kind: "branch" | "user", delta: number) {
    setError(null);
    setExtrasMessage(null);
    setExtrasBusy(true);
    try {
      const res = await MySubscriptionApi.changeExtras(kind, delta);
      if (res.data.checkoutUrl) {
        window.location.href = res.data.checkoutUrl;
        return;
      }
      setExtrasMessage(t.mySubscription.extrasDone);
      await load();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setExtrasBusy(false);
    }
  }

  async function upgradeTo(planCode: string) {
    if (!window.confirm(t.mySubscription.upgradeConfirm)) return;
    setError(null);
    setExtrasMessage(null);
    setExtrasBusy(true);
    try {
      await MySubscriptionApi.upgradePlan(planCode);
      setExtrasMessage(t.mySubscription.upgradeDone);
      await load();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setExtrasBusy(false);
    }
  }

  function extraRow(kind: "branch" | "user", label: string, used: number, included: number, paid: number, price: number, available: boolean) {
    const unlimited = included >= 1_000_000;
    return (
      <tr key={kind}>
        <td><strong>{label}</strong></td>
        <td>
          {used} <span className="text-muted">/ {unlimited ? t.mySubscription.unlimited : `${included} ${t.mySubscription.extraIncluded}`}{paid > 0 ? ` + ${paid} ${t.mySubscription.extraPaidCount}` : ""}</span>
        </td>
        <td className="mono">{price} {subscription?.currency} <span className="text-muted">{t.mySubscription.extraPriceNote}</span></td>
        <td style={{ whiteSpace: "nowrap" }}>
          {available ? (
            <>
              <button className="btn btn-secondary" type="button" disabled={extrasBusy || paid <= 0 || used - included >= paid} onClick={() => changeExtra(kind, -1)}>− {t.mySubscription.extraRemove}</button>{" "}
              <button className="btn" type="button" disabled={extrasBusy} onClick={() => changeExtra(kind, 1)}>+ {t.mySubscription.extraAdd}</button>
            </>
          ) : (
            <span className="text-muted">{t.mySubscription.extraUnavailable}</span>
          )}
        </td>
      </tr>
    );
  }

  if (loading) return <div className="text-muted" style={{ padding: 40 }}>{t.common.loading}</div>;

  return (
    <div>
      <div className="page-header">
        <h1>{t.mySubscription.title}</h1>
      </div>
      <p className="text-muted">{outsideEgypt && cardOptions?.enabled ? t.mySubscription.introCard : t.mySubscription.intro}</p>

      {error && <div className="alert-error">{error}</div>}
      {successMessage && (
        <div className="card" style={{ borderColor: "var(--color-success)" }}>
          <strong className="text-success">{successMessage}</strong>
        </div>
      )}

      {subscription && (
        <div className="card">
          <h3 style={{ marginTop: 0 }}>{t.mySubscription.currentPlan}</h3>
          <table>
            <tbody>
              <tr>
                <td>{t.mySubscription.currentPlan}</td>
                <td><strong>{lang === "en" ? (PLAN_NAME_EN[subscription.planCode?.toLowerCase()] ?? subscription.planNameAr) : subscription.planNameAr}</strong></td>
              </tr>
              <tr>
                <td>{t.common.status}</td>
                <td>
                  <span className={`badge ${subscription.status === 1 ? "badge-posted" : subscription.status >= 2 ? "badge-draft" : ""}`}>
                    {t.mySubscription[SUBSCRIPTION_STATUS_KEY[subscription.status] as keyof typeof t.mySubscription] as string}
                  </span>
                </td>
              </tr>
              <tr>
                <td>{t.mySubscription.period}</td>
                <td>{new Date(subscription.currentPeriodStart).toLocaleDateString()} — {new Date(subscription.currentPeriodEnd).toLocaleDateString()}</td>
              </tr>
              {!peopleOnly && (
                <tr>
                  <td>{t.mySubscription.branchesUsage}</td>
                  <td>{usageCell(subscription.currentBranches, subscription.includedBranches, extras ? 0 : subscription.extraBranchPrice, subscription.currency)}</td>
                </tr>
              )}
              <tr>
                <td>{peopleOnly ? t.mySubscription.employeesUsage : t.mySubscription.usersUsage}</td>
                <td>{usageCell(subscription.currentUsers, subscription.includedUsers, extras ? 0 : subscription.extraUserPrice, subscription.currency)}</td>
              </tr>
              <tr>
                <td>{t.mySubscription.outstanding}</td>
                <td>
                  {subscription.outstandingAmount > 0 ? (
                    <strong className="text-danger mono">{subscription.outstandingAmount.toLocaleString()} {subscription.currency}</strong>
                  ) : (
                    <span className="text-success">{t.mySubscription.noOutstanding}</span>
                  )}
                </td>
              </tr>
              {aiCredits !== null && <tr><td>{t.mySubscription.aiCredits}</td><td>{aiCredits}</td></tr>}
            </tbody>
          </table>
          <p className="text-muted" style={{ marginBottom: 0 }}>{t.mySubscription.aiCreditsHint}</p>
        </div>
      )}

      {freePlan?.isFreeBooks && (
        <div className="card" style={{ marginBottom: 16 }}>
          <h3 style={{ marginTop: 0 }}>{freePlan.planName ? `${t.mySubscription.freePlanTitleGeneric} (${freePlan.planName})` : t.mySubscription.freePlanTitle}</h3>
          <p className="text-muted" style={{ marginTop: 0 }}>{t.mySubscription.freePlanHint}</p>
          <table>
            <tbody>
              <tr><td>{t.mySubscription.usersUsage}</td><td>{freePlan.usedUsers} / {freePlan.includedUsers}</td></tr>
              {freePlan.isHr
                ? <tr><td>{t.mySubscription.employeesUsage}</td><td>{freePlan.usedEmployees ?? 0} / {freePlan.includedEmployees ?? 0}</td></tr>
                : <tr><td>{t.mySubscription.branchesUsage}</td><td>{freePlan.usedBranches} / {freePlan.includedBranches}</td></tr>}
              {freeExpiry && (
                <tr><td>{t.mySubscription.freePeriodEnds}</td><td>{new Date(freeExpiry.endsAtUtc).toLocaleDateString()}{freeExpiry.phase === "Free" ? ` (${freeExpiry.daysLeft} ${t.mySubscription.daysLeft})` : ""}</td></tr>
              )}
              {standalone && (
                <tr><td>{t.mySubscription.paidVersion}</td><td>{standalone.price} {standalone.currency} {t.mySubscription.perMonth}{standalone.includedEmployees ? ` · ${t.mySubscription.upToEmployees.replace("{n}", String(standalone.includedEmployees))}` : ` · ${t.mySubscription.upToUsers.replace("{n}", String(standalone.includedUsers))}`}</td></tr>
              )}
              {!freePlan.isHr && freePlan.planName === "Roma Accounting" && (
                <tr><td>{t.mySubscription.freePlanInvoices}</td><td>{freePlan.usedInvoicesThisMonth}{freePlan.includedInvoicesPerMonth > 0 ? ` / ${freePlan.includedInvoicesPerMonth}` : ""}</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      <div className="card">
        <h3 style={{ marginTop: 0 }}>{t.mySubscription.invoicesTitle}</h3>
        {invoices.length === 0 && <div className="text-muted">{t.mySubscription.noInvoices}</div>}
        {invoices.length > 0 && (
          <table>
            <thead>
              <tr>
                <th>{t.mySubscription.invoicePeriod}</th>
                <th>{t.mySubscription.invoiceAmount}</th>
                <th>{t.mySubscription.invoiceStatus}</th>
                <th>{t.mySubscription.invoiceDue}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {invoices.map((inv) => (
                <tr key={inv.id}>
                  <td>{new Date(inv.periodStart).toLocaleDateString()} — {new Date(inv.periodEnd).toLocaleDateString()}</td>
                  <td className="mono">{inv.totalAmount.toLocaleString()} {inv.currency}</td>
                  <td>
                    <span className={`badge ${inv.status === 1 ? "badge-posted" : "badge-draft"}`}>
                      {t.mySubscription[INVOICE_STATUS_KEY[inv.status] as keyof typeof t.mySubscription] as string}
                    </span>
                  </td>
                  <td>{new Date(inv.dueDateUtc).toLocaleDateString()}</td>
                  <td style={{ display: "flex", gap: 6 }}>
                    <button className="btn btn-secondary btn-sm" onClick={() => openInvoicePdf(inv.id)}>
                      {t.mySubscription.invoicePdfBtn}
                    </button>
                    {inv.status === 0 && (
                      <button className="btn btn-secondary btn-sm" onClick={() => startReport(inv)}>
                        {t.mySubscription.reportPaymentBtn}
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {reportingInvoice && (
        <div className="card" style={{ borderInlineStart: "4px solid var(--color-primary)" }}>
          <h3 style={{ marginTop: 0 }}>{t.mySubscription.reportPaymentTitle}</h3>
          <form onSubmit={submitReport}>
            <div className="form-grid">
              <div className="form-field">
                <label>{t.mySubscription.paymentReferenceLabel}</label>
                <input value={paymentReference} onChange={(e) => setPaymentReference(e.target.value)} />
              </div>
              <div className="form-field">
                <label>{t.mySubscription.paymentNoteLabel}</label>
                <input value={note} onChange={(e) => setNote(e.target.value)} />
              </div>
            </div>
            <div style={{ display: "flex", gap: 8, marginTop: 14 }}>
              <button className="btn btn-primary" type="submit" disabled={submitting}>
                {submitting ? t.common.loading : t.mySubscription.submitReport}
              </button>
              <button className="btn btn-secondary" type="button" onClick={() => setReportingInvoice(null)}>
                {t.mySubscription.cancel}
              </button>
            </div>
          </form>
        </div>
      )}

      {extras && outsideEgypt && !freePlan?.isFreeBooks && (
        <div className="card">
          <h3 style={{ marginTop: 0 }}>{t.mySubscription.extrasTitle}</h3>
          <p className="text-muted">{t.mySubscription.extrasIntro}</p>
          {extrasPaid && <div className="alert-success" style={{ marginBottom: 12 }}>{t.mySubscription.extrasCheckoutDone}</div>}
          {extrasMessage && <div className="alert-success" style={{ marginBottom: 12 }}>{extrasMessage}</div>}
          <table>
            <tbody>
              {!extras.isHr && extraRow("branch", t.mySubscription.extraBranches, extras.usedBranches, extras.includedBranches, extras.paidBranches, extras.branchPrice, extras.branchAvailable)}
              {extraRow("user", extras.isHr ? t.mySubscription.extraEmployees : t.mySubscription.extraUsers, extras.usedUsers, extras.includedUsers, extras.paidUsers, extras.userPrice, extras.userAvailable)}
            </tbody>
          </table>
          {extras.upgradePlans.length > 0 && (
            <div style={{ display: "flex", gap: 10, flexWrap: "wrap", alignItems: "center", marginTop: 16 }}>
              <strong>{t.mySubscription.upgradeTitle}:</strong>
              {extras.upgradePlans.map((code) => (
                <button key={code} className="btn btn-secondary" type="button" disabled={extrasBusy} onClick={() => upgradeTo(code)}>
                  {t.mySubscription.upgradeBtn} {t.mySubscription.cardPlanNames[code as keyof typeof t.mySubscription.cardPlanNames] ?? code}
                </button>
              ))}
            </div>
          )}
        </div>
      )}

      <div className="card">
        <h3 style={{ marginTop: 0 }}>{outsideEgypt ? t.mySubscription.cardPaymentTitle : t.mySubscription.bankTransferTitle}</h3>
        {justPaid && <div className="alert-success" style={{ marginBottom: 12 }}>{t.mySubscription.cardPaid}</div>}
        {outsideEgypt && cardOptions?.enabled && (() => {
          const selected = cardOptions.plans.find((p) => p.planCode === cardPlan) ?? cardOptions.plans[0];
          return (
            <div style={{ display: "flex", gap: 10, flexWrap: "wrap", alignItems: "center", marginBottom: 12 }}>
              <select value={selected?.planCode ?? ""} onChange={(e) => setCardPlan(e.target.value)}>
                {cardOptions.plans.map((p) => (
                  <option key={p.planCode} value={p.planCode}>{t.mySubscription.cardPlanNames[p.planCode as keyof typeof t.mySubscription.cardPlanNames] ?? p.planCode}</option>
                ))}
              </select>
              <select value={cardAnnual && selected?.annual ? "annual" : "monthly"} onChange={(e) => setCardAnnual(e.target.value === "annual")}>
                {selected?.monthly && <option value="monthly">{t.mySubscription.cardMonthly}</option>}
                {selected?.annual && <option value="annual">{t.mySubscription.cardAnnual}</option>}
              </select>
              <button className="btn" type="button" disabled={startingCheckout || !selected} onClick={startCardCheckout}>
                {startingCheckout ? t.common.loading : t.mySubscription.cardPay}
              </button>
              <div className="text-muted" style={{ flexBasis: "100%" }}>{t.mySubscription.cardNote}</div>
            </div>
          );
        })()}
        {outsideEgypt && !cardOptions?.enabled && extras?.enabled && !freePlan?.isFreeBooks && <div className="text-muted">{t.mySubscription.cardActive}</div>}
        {outsideEgypt && (
          <div style={{ textAlign: "center", marginTop: 8 }}>
            <h4 style={{ marginBottom: 6 }}>{t.mySubscription.payPalTitle}</h4>
            <img src="/paypal-qr.png" alt="PayPal QR" width={220} height={220} style={{ borderRadius: 8, maxWidth: "100%" }} />
            <p className="text-muted" style={{ margin: "6px 0 0" }}>{t.mySubscription.payPalHow}</p>
          </div>
        )}
        {!outsideEgypt && !bankInfo?.configured && !(outsideEgypt && cardOptions?.enabled) && !(outsideEgypt && extras?.enabled) && <div className="text-muted">{outsideEgypt ? t.mySubscription.cardPaymentSoon : t.mySubscription.bankNotConfigured}</div>}
        {bankInfo?.configured && subscription && subscription.outstandingAmount > 0 && (
          <div style={{ display: "flex", gap: 10, alignItems: "center", marginBottom: 12 }}>
            <span>{t.mySubscription.outstanding}:</span>
            <strong className="mono">{subscription.outstandingAmount} {subscription.currency}</strong>
            {copyButton("amountDue", String(subscription.outstandingAmount))}
          </div>
        )}
        {bankInfo?.configured && (bankInfo.iban || bankInfo.accountName) && (
          <table>
            <tbody>
              {([
                ["accountName", bankInfo.accountName],
                ["iban", bankInfo.iban],
                ["swift", bankInfo.swift],
                ["bankName", bankInfo.bankName],
              ] as const).map(([field, value]) =>
                value ? (
                  <tr key={field}>
                    <td>{t.mySubscription[field]}</td>
                    <td className="mono">{value}</td>
                    <td>{copyButton(field, value)}</td>
                  </tr>
                ) : null
              )}
            </tbody>
          </table>
        )}
        {bankInfo?.instaPayMobile && (
          <>
            <h4>{t.mySubscription.instaPayTitle}</h4>
            <table>
              <tbody>
                <tr>
                  <td>{t.mySubscription.instaPayMobile}</td>
                  <td className="mono">{bankInfo.instaPayMobile}</td>
                  <td>{copyButton("instaPayMobile", bankInfo.instaPayMobile!)}</td>
                </tr>
              </tbody>
            </table>
          </>
        )}
      </div>
    </div>
  );
}
