import { useEffect, useState } from "react";
import { CompanyProfileApi, type CompanyProfile } from "../api/services";
import { getErrorMessage } from "../api/client";
import { useLanguage } from "../i18n/LanguageContext";

const empty: CompanyProfile = { companyNameAr: "", companyNameEn: "", taxRegistrationNumber: "", commercialRegisterNumber: "", address: "", city: "", phone: "" };

/** The company's own details. They are printed on every invoice and payslip, so a new customer needs to be able to set them first thing. */
export default function CompanyProfilePage() {
  const { lang } = useLanguage();
  const ar = lang === "ar";
  const [form, setForm] = useState<CompanyProfile>(empty);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    CompanyProfileApi.get()
      .then((r) => setForm({ ...empty, ...r.data }))
      .catch((e) => setError(getErrorMessage(e)))
      .finally(() => setLoading(false));
  }, []);

  const set = (k: keyof CompanyProfile, v: string) => { setSaved(false); setForm((f) => ({ ...f, [k]: v })); };
  const orNull = (v: string | null) => (v && v.trim() ? v.trim() : null);

  async function save(e: React.FormEvent) {
    e.preventDefault();
    setError(null); setSaving(true); setSaved(false);
    try {
      const r = await CompanyProfileApi.update({
        companyNameAr: form.companyNameAr.trim(), companyNameEn: form.companyNameEn.trim(),
        taxRegistrationNumber: orNull(form.taxRegistrationNumber), commercialRegisterNumber: orNull(form.commercialRegisterNumber),
        address: orNull(form.address), city: orNull(form.city), phone: orNull(form.phone),
      });
      setForm({ ...empty, ...r.data });
      setSaved(true);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  }

  if (loading) return <div className="text-muted">{ar ? "جارٍ التحميل…" : "Loading…"}</div>;
  const field = (k: keyof CompanyProfile, label: string, opts?: { required?: boolean; dir?: "ltr" | "rtl" }) => (
    <div className="form-field">
      <label>{label}</label>
      <input value={form[k] ?? ""} onChange={(e) => set(k, e.target.value)} required={opts?.required} dir={opts?.dir} />
    </div>
  );

  return (
    <div style={{ maxWidth: 720 }}>
      <h1 style={{ marginTop: 0 }}>{ar ? "بيانات الشركة" : "Company profile"}</h1>
      <p className="text-muted">{ar ? "البيانات دي بتظهر على الفواتير وكشوف الرواتب اللي بتطبعها." : "These details are printed on the invoices and payslips you issue."}</p>
      {error && <div className="alert-error">{error}</div>}
      {saved && <div className="alert-success" role="status" style={{ marginBottom: 12 }}>{ar ? "اتحفظت." : "Saved."}</div>}
      <form className="card" onSubmit={save}>
        <div className="form-grid">
          {field("companyNameAr", ar ? "اسم الشركة بالعربي" : "Company name (Arabic)", { required: true })}
          {field("companyNameEn", ar ? "اسم الشركة بالإنجليزي" : "Company name (English)")}
          {field("taxRegistrationNumber", ar ? "الرقم الضريبي" : "Tax registration number", { dir: "ltr" })}
          {field("commercialRegisterNumber", ar ? "السجل التجاري" : "Commercial register number", { dir: "ltr" })}
          {field("address", ar ? "العنوان" : "Address")}
          {field("city", ar ? "المدينة" : "City")}
          {field("phone", ar ? "التليفون" : "Phone", { dir: "ltr" })}
        </div>
        <button className="btn" type="submit" disabled={saving} style={{ marginTop: 14 }}>{saving ? (ar ? "جارٍ الحفظ…" : "Saving…") : (ar ? "حفظ" : "Save")}</button>
      </form>
    </div>
  );
}
