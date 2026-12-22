import UpgradeHint from "./UpgradeHint";
import FreeExpiryBanner from "./FreeExpiryBanner";
import HelpButton from "./HelpButton";
import TableScrollHint from "./TableScrollHint";
import FeedbackButton from "./FeedbackButton";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link, NavLink, useLocation } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { ProductScope } from "../api/types";
import { useTheme } from "../context/ThemeContext";
import { useLanguage } from "../i18n/LanguageContext";
import { usePortalManifest } from "../utils/pwa";
import { IconUsers, IconCheck, IconClock, IconBuilding, IconBriefcase, IconFile, IconWallet, IconDollar, IconBarChart, IconGrid, IconCalendar, IconSun, IconMoon, IconShield, IconChat, IconMenuToggle } from "./icons";

/// <summary>A distinct-branded shell for the same HR pages the main app already has under /hr/* — same
/// components, same data, same login, just its own accent color and a side navigation menu (like the restaurant portal) scoped to HR so it reads as its own product ("ROMA
/// People") rather than a corner of the full ERP.</summary>
export default function PeopleLayout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  const { t, lang, setLang } = useLanguage();
  const { theme, toggleTheme } = useTheme();
  usePortalManifest("people");
  const location = useLocation();
  const navRef = useRef<HTMLDivElement>(null);
  const [openDropdown, setOpenDropdown] = useState<string | null>(null);
  const hoverOpenedAt = useRef(0);
  const [sheet, setSheet] = useState<string | null>(null);
  // Same behaviour as the accounting menu: any tap on a screen, or anywhere outside the list, closes it and shows the page.
  useEffect(() => { setOpenDropdown(null); setSheet(null); }, [location.pathname]);
  useEffect(() => {
    if (!openDropdown) return;
    const onDown = (e: MouseEvent) => { if (navRef.current && !navRef.current.contains(e.target as Node)) setOpenDropdown(null); };
    document.addEventListener("mousedown", onDown);
    return () => document.removeEventListener("mousedown", onDown);
  }, [openDropdown]);

  // A tenant that signed up for ROMA People only has no ERP to go back to — the portal stands alone for them.
  const peopleOnly = user?.productScope === ProductScope.PeopleOnly;
  const isAdmin = user?.roles.includes("Admin") ?? false;
  const isHrManager = isAdmin || (user?.roles.includes("HR") ?? false);
  const isHr = isAdmin || user?.roles.includes("HR") || (user?.modules.includes("HR") ?? false);

  type NavItem = { to: string; label: string; icon: ReactNode; end?: boolean };
  const selfServiceLinks: NavItem[] = [
    { to: "/people", label: t.nav.dashboard, icon: <IconGrid />, end: true },
    { to: "/people/attendance", label: t.hr.attendanceTitle, icon: <IconClock /> },
    { to: "/people/my-requests", label: t.hr.myRequests, icon: <IconCheck /> },
    { to: "/people/my-schedule", label: t.hr.mySchedule, icon: <IconCalendar /> },
    { to: "/people/my-reviews", label: t.hr.myReviews, icon: <IconCheck /> },
    { to: "/people/my-surveys", label: t.hr.mySurveys, icon: <IconChat /> },
  ];

  const managerLinks: NavItem[] = [
    { to: "/people/calendar", label: t.hr.hrCalendarTitle, icon: <IconCalendar /> },
    { to: "/people/employees", label: t.nav.employees, icon: <IconUsers /> },
    ...(isHrManager ? [{ to: "/people/users", label: t.nav.users, icon: <IconShield /> }] : []),
    { to: "/people/departments", label: t.nav.departments, icon: <IconBuilding /> },
    { to: "/people/positions", label: t.nav.positions, icon: <IconBriefcase /> },
    { to: "/people/employee-contracts", label: t.hr.employeeContractsTitle, icon: <IconFile /> },
    { to: "/people/salary-components", label: t.hr.salaryComponentsTitle, icon: <IconWallet /> },
    { to: "/people/payroll", label: t.nav.payroll, icon: <IconDollar /> },
    ...(isHrManager ? [{ to: "/people/payroll-settings", label: t.hr.payrollSettingsTitle, icon: <IconWallet /> }] : []),
    { to: "/people/employee-debts", label: t.nav.employeeDebts, icon: <IconWallet /> },
    { to: "/people/labor-report", label: t.hr.laborReportTitle, icon: <IconBarChart /> },
    { to: "/people/work-locations", label: t.hr.workLocationsTitle, icon: <IconGrid /> },
    { to: "/people/shifts", label: t.hr.shiftsTitle, icon: <IconCalendar /> },
    { to: "/people/recruitment", label: t.hr.recruitmentTitle, icon: <IconUsers /> },
    { to: "/people/performance", label: t.hr.performanceTitle, icon: <IconBarChart /> },
    { to: "/people/surveys", label: t.hr.surveysTitle, icon: <IconChat /> },
    { to: "/people/employee-requests", label: t.hr.employeeRequestsTitle, icon: <IconCheck /> },
    ...(isAdmin ? [{ to: "/people/subscription", label: t.mySubscription.title, icon: <IconDollar /> }, { to: "/people/company-profile", label: lang === "ar" ? "بيانات الشركة" : "Company profile", icon: <IconBuilding /> }] : []),
  ];

  const byTo = (...paths: string[]) => managerLinks.filter((l) => paths.includes(l.to));
  const groups: { section: string; items: NavItem[] }[] = [
    { section: t.nav.general, items: [...selfServiceLinks, ...byTo("/people/subscription", "/people/company-profile")] },
    ...(isHr
      ? [
          { section: t.nav.employees, items: byTo("/people/calendar", "/people/employees", "/people/users", "/people/departments", "/people/positions", "/people/employee-contracts") },
          { section: t.nav.payroll, items: byTo("/people/salary-components", "/people/payroll", "/people/payroll-settings", "/people/employee-debts", "/people/labor-report") },
          { section: t.hr.attendanceTitle, items: byTo("/people/work-locations", "/people/shifts") },
          { section: t.hr.performanceTitle, items: byTo("/people/recruitment", "/people/performance", "/people/surveys", "/people/employee-requests") },
        ]
      : []),
  ];
  const activeSection = groups.find((g) => g.items.some((i) => (i.end ? location.pathname === i.to : location.pathname.startsWith(i.to))))?.section ?? null;

  // On a phone it works like an app: a bar at the bottom with a few groups; each opens a sheet of icons.
  const ar = lang === "ar";
  const meItems = selfServiceLinks.filter((l) => !l.end);
  const moreItems: NavItem[] = [...(isHr ? groups[4]?.items ?? [] : []), ...byTo("/people/subscription")];
  const phoneTabs: { key: string; label: string; icon: ReactNode; to?: string; items?: NavItem[] }[] = [
    { key: "home", label: t.nav.dashboard, icon: <IconGrid />, to: "/people" },
    { key: "me", label: ar ? "أنا" : "Me", icon: <IconClock />, items: meItems },
    ...(isHr ? [
      { key: "team", label: t.nav.employees, icon: <IconUsers />, items: [...(groups[1]?.items ?? []), ...(groups[3]?.items ?? [])] },
      { key: "pay", label: t.nav.payroll, icon: <IconDollar />, items: groups[2]?.items ?? [] },
    ] : []),
    { key: "more", label: ar ? "المزيد" : "More", icon: <IconMenuToggle collapsed />, items: moreItems },
  ];
  const openTab = phoneTabs.find((x) => x.key === sheet);

  return (
    <div className="topnav-shell people-shell people-theme">
      <header className="topnav-header">
        <div className="topnav-brand-row">
          <span className="brand-text" style={{ display: "inline-flex", alignItems: "center", gap: 10 }}>
            <img src="/roma-logo.png" alt="" width={28} height={28} style={{ borderRadius: 8 }} />
            {t.peopleAppName}
          </span>
          <div className="people-phone-icons">
            <button className="sidebar-toggle" onClick={toggleTheme} title={theme === "dark" ? t.lightMode : t.darkMode}>
              {theme === "dark" ? <IconSun /> : <IconMoon />}
            </button>
            {!peopleOnly && (
              <Link to="/" className="sidebar-toggle" title={t.backToRomaErp} aria-label={t.backToRomaErp} style={{ display: "inline-flex", alignItems: "center", justifyContent: "center" }}>
                <img src="/roma-logo.png" alt="" width={22} height={22} style={{ borderRadius: 6 }} />
              </Link>
            )}
          </div>
          <div className="topnav-actions">
            <span className="topnav-user">{user?.fullName}</span>
            {!peopleOnly && (
              <Link to="/" className="sidebar-toggle" title={t.backToRomaErp} aria-label={t.backToRomaErp} style={{ display: "inline-flex", alignItems: "center", justifyContent: "center" }}>
                <img src="/roma-logo.png" alt="" width={22} height={22} style={{ borderRadius: 6 }} />
              </Link>
            )}
            <TableScrollHint />
            <HelpButton />
            <FeedbackButton />
            <button className="sidebar-toggle" onClick={toggleTheme} title={theme === "dark" ? t.lightMode : t.darkMode}>
              {theme === "dark" ? <IconSun /> : <IconMoon />}
            </button>
            <button className="btn btn-secondary btn-sm" onClick={() => setLang(lang === "ar" ? "en" : "ar")} title={t.language}>
              {lang === "ar" ? "EN" : "AR"}
            </button>
            <button className="btn btn-secondary btn-sm" onClick={logout}>
              {t.logout}
            </button>
          </div>
        </div>
        <div ref={navRef} className="topnav-menu" onPointerLeave={(e) => { if (e.pointerType === "mouse") setOpenDropdown(null); }}>
          <nav className="topnav-links">
            {groups.map((group) => (
              <div key={group.section} className="topnav-item">
                <button
                  className={"topnav-link" + (activeSection === group.section ? " active" : "")}
                  onPointerEnter={(e) => { if (e.pointerType === "mouse") { hoverOpenedAt.current = Date.now(); setOpenDropdown(group.section); } }}
                  onClick={() => setOpenDropdown((cur) => (cur === group.section && Date.now() - hoverOpenedAt.current > 700 ? null : group.section))}
                >
                  <span>{group.section}</span>
                </button>
                {openDropdown === group.section && (
                  <div className="topnav-dropdown">
                    <div className="dash-app-grid">
                      {group.items.map((item) => (
                        <NavLink key={item.to} to={item.to} end={item.end} className="dash-app-tile" onClick={() => setOpenDropdown(null)}>
                          <span className="dash-app-tile-icon">{item.icon}</span>
                          <span>{item.label}</span>
                        </NavLink>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            ))}
          </nav>
        </div>
      </header>
      <main className="topnav-content"><FreeExpiryBanner /><UpgradeHint />{children}</main>
      <nav className="people-bottom-nav">
        {phoneTabs.map((tab) => {
          const active = tab.to ? location.pathname === tab.to : (tab.items ?? []).some((i) => location.pathname.startsWith(i.to));
          const cls = "people-bottom-tab" + (active || sheet === tab.key ? " active" : "");
          return tab.to ? (
            <NavLink key={tab.key} to={tab.to} end className={cls}>{tab.icon}<span>{tab.label}</span></NavLink>
          ) : (
            <button key={tab.key} className={cls} onClick={() => setSheet((c) => (c === tab.key ? null : tab.key))}>{tab.icon}<span>{tab.label}</span></button>
          );
        })}
      </nav>
      {openTab && (
        <>
          <div className="people-sheet-backdrop" onClick={() => setSheet(null)} />
          <div className="people-sheet" role="dialog">
            <div className="people-sheet-title">{openTab.label}</div>
            <div className="dash-app-grid">
              {(openTab.items ?? []).map((item) => (
                <NavLink key={item.to} to={item.to} className="dash-app-tile" onClick={() => setSheet(null)}>
                  <span className="dash-app-tile-icon">{item.icon}</span>
                  <span>{item.label}</span>
                </NavLink>
              ))}
            </div>
            {openTab.key === "more" && (
              <div className="people-sheet-actions">
                <button className="btn btn-secondary btn-sm" onClick={() => setLang(lang === "ar" ? "en" : "ar")}>{lang === "ar" ? "EN" : "AR"}</button>
                <button className="btn btn-secondary btn-sm" onClick={logout}>{t.logout}</button>
              </div>
            )}
          </div>
        </>
      )}
      <footer style={{ textAlign: "center", padding: "12px 0", fontSize: 12 }} className="text-muted">
        {t.poweredByRomaErp}
        {localStorage.getItem("companyCode") && (
          <span dir="ltr" style={{ display: "block", marginTop: 4 }}>
            {t.login.companyCode}: {localStorage.getItem("companyCode")}
          </span>
        )}
      </footer>
    </div>
  );
}
