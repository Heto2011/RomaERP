import { useState, type FormEvent } from "react";
import { useNavigate, Link } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { getErrorMessage } from "../api/client";
import { useLanguage } from "../i18n/LanguageContext";
import { usePortalManifest } from "../utils/pwa";
import PasswordInput from "../components/PasswordInput";

/// <summary>A distinct front door for customers who only use ROMA People — same login API/tenant as the
/// main app, but branded and landing straight in the People portal, so an HR-only customer never has to
/// see or understand the full RomaERP dashboard/login to reach the product they actually signed up for.</summary>
export default function PeopleLogin() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const { t, lang, setLang } = useLanguage();
  usePortalManifest("people");
  const [companyCode, setCompanyCode] = useState(() => localStorage.getItem("companyCode") ?? "");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      await login(companyCode.trim().toLowerCase(), email, password);
      navigate("/people");
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="login-page people-theme">
      <div className="login-card">
        <div style={{ display: "flex", justifyContent: "flex-end" }}>
          <button className="btn btn-secondary btn-sm" onClick={() => setLang(lang === "ar" ? "en" : "ar")}>
            {t.language}
          </button>
        </div>
        <img src="/roma-logo.png" alt="Roma Group" className="login-logo" />
        <h1>{t.peopleAppName}</h1>
        <p>{t.peopleSubtitle}</p>
        {error && <div className="alert-error">{error}</div>}
        <form onSubmit={handleSubmit} style={{ display: "flex", flexDirection: "column", gap: 14 }}>
          <div className="form-field">
            <label>{t.login.companyCode}</label>
            <input type="text" value={companyCode} onChange={(e) => setCompanyCode(e.target.value)} required />
          </div>
          <div className="form-field">
            <label>{t.login.email}</label>
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </div>
          <div className="form-field">
            <label>{t.login.password}</label>
            <PasswordInput value={password} onChange={setPassword} required />
          </div>
          <button className="btn" type="submit" disabled={loading}>
            {loading ? t.login.submitting : t.login.submit}
          </button>
        </form>
        <p style={{ textAlign: "center", fontSize: 12, marginTop: 12 }}>
          <a href="/privacy.html" target="_blank" rel="noopener noreferrer">{lang === "ar" ? "سياسة الخصوصية" : "Privacy policy"}</a>
          {" · "}
          <a href="/terms.html" target="_blank" rel="noopener noreferrer">{lang === "ar" ? "الشروط والأحكام" : "Terms"}</a>
        </p>
        <p style={{ marginTop: 12, fontSize: 13 }}>
          <Link to="/forgot-password?p=people">{t.login.forgotPassword}</Link>
        </p>
        <p style={{ marginTop: 16, fontSize: 13 }} className="text-muted">
          {t.poweredByRomaErp}
        </p>
      </div>
    </div>
  );
}
