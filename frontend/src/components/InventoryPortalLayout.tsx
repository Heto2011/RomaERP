import HelpButton from "./HelpButton";
import FreeExpiryBanner from "./FreeExpiryBanner";
import TableScrollHint from "./TableScrollHint";
import FeedbackButton from "./FeedbackButton";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link, NavLink, useLocation } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { useTheme } from "../context/ThemeContext";
import { useLanguage } from "../i18n/LanguageContext";
import { usePortalManifest } from "../utils/pwa";
import {
  IconBox,
  IconArchive,
  IconRefresh,
  IconClock,
  IconSwap,
  IconCheck,
  IconTrendDown,
  IconBarChart,
  IconSun,
  IconMoon,
  IconMenuToggle,
} from "./icons";

/// <summary>A distinct-branded shell for the inventory/warehouse pages — same components, same data, same
/// login as the existing /inventory/* section — just its own accent color and name ("ROMA Inventory"), the
/// same treatment PeopleLayout/RestaurantPortalLayout give the HR and POS modules.</summary>
export default function InventoryPortalLayout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  const { t, lang, setLang } = useLanguage();
  const { theme, toggleTheme } = useTheme();
  usePortalManifest("inventory");
  const location = useLocation();
  const navRef = useRef<HTMLDivElement>(null);
  const hoverOpenedAt = useRef(0);
  const [openDropdown, setOpenDropdown] = useState<string | null>(null);
  const [sheet, setSheet] = useState<string | null>(null);
  // Any tap on a screen, or anywhere outside the list, closes it and shows the page.
  useEffect(() => { setOpenDropdown(null); setSheet(null); }, [location.pathname]);
  useEffect(() => {
    if (!openDropdown) return;
    const onDown = (e: MouseEvent) => { if (navRef.current && !navRef.current.contains(e.target as Node)) setOpenDropdown(null); };
    document.addEventListener("mousedown", onDown);
    return () => document.removeEventListener("mousedown", onDown);
  }, [openDropdown]);

  type NavItem = { to: string; label: string; icon: ReactNode };
  const links: NavItem[] = [
    { to: "/inventory-portal/items", label: t.nav.items, icon: <IconBox /> },
    { to: "/inventory-portal/warehouses", label: t.nav.warehouses, icon: <IconArchive /> },
    { to: "/inventory-portal/manufacturing", label: t.inventory.manufacturingTitle, icon: <IconRefresh /> },
    { to: "/inventory-portal/expiring-stock", label: t.inventory.expiringStockTitle, icon: <IconClock /> },
    { to: "/inventory-portal/movements", label: t.nav.stockMovements, icon: <IconSwap /> },
    { to: "/inventory-portal/physical-stock-counts", label: t.inventory.physicalStockCountsTitle, icon: <IconCheck /> },
    { to: "/inventory-portal/waste-entries", label: t.inventory.wasteEntriesTitle, icon: <IconTrendDown /> },
    { to: "/inventory-portal/reports/stock-valuation", label: t.inventory.stockValuationTitle, icon: <IconBarChart /> },
    { to: "/inventory-portal/reports/reorder-suggestions", label: t.inventory.reorderSuggestionsTitle, icon: <IconBarChart /> },
    { to: "/inventory-portal/reports/movement-analysis", label: t.inventory.inventoryReports, icon: <IconBarChart /> },
    { to: "/inventory-portal/reports/purchase-price-variance", label: t.inventory.purchasePriceVarianceTitle, icon: <IconBarChart /> },
    { to: "/inventory-portal/reports/recipe-cost", label: t.inventory.navRealProductCost, icon: <IconBarChart /> },
    { to: "/inventory-portal/reports/waste-analysis", label: t.inventory.wasteAnalysisTitle, icon: <IconBarChart /> },
  ];

  const ar = lang === "ar";
  const reports = links.filter((l) => l.to.includes("/reports/"));
  const stock = links.filter((l) => !l.to.includes("/reports/"));
  const groups: { section: string; items: NavItem[] }[] = [
    { section: t.nav.inventory, items: stock },
    { section: ar ? "تقارير المخزون" : "Stock reports", items: reports },
  ];
  const activeSection = groups.find((g) => g.items.some((i) => location.pathname.startsWith(i.to)))?.section ?? null;

  // On a phone it works like an app: a bar at the bottom with a few groups; each opens a sheet of icons.
  const phoneTabs: { key: string; label: string; icon: ReactNode; to?: string; items?: NavItem[] }[] = [
    { key: "items", label: t.nav.items, icon: <IconBox />, to: "/inventory-portal/items" },
    { key: "stock", label: t.nav.inventory, icon: <IconArchive />, items: stock.filter((l) => !l.to.endsWith("/items")) },
    { key: "reports", label: ar ? "التقارير" : "Reports", icon: <IconBarChart />, items: reports },
    { key: "more", label: ar ? "المزيد" : "More", icon: <IconMenuToggle collapsed />, items: [] },
  ];
  const openTab = phoneTabs.find((x) => x.key === sheet);

  return (
    <div className="topnav-shell people-shell inventory-theme">
      <header className="topnav-header">
        <div className="topnav-brand-row">
          <span className="brand-text">{t.inventoryAppName}</span>
          <div className="people-phone-icons">
            <button className="sidebar-toggle" onClick={toggleTheme} title={theme === "dark" ? t.lightMode : t.darkMode}>
              {theme === "dark" ? <IconSun /> : <IconMoon />}
            </button>
            <Link to="/" className="sidebar-toggle" title={t.backToRomaErp} aria-label={t.backToRomaErp} style={{ display: "inline-flex", alignItems: "center", justifyContent: "center" }}>
              <img src="/roma-logo.png" alt="" width={22} height={22} style={{ borderRadius: 6 }} />
            </Link>
          </div>
          <div className="topnav-actions">
            <span className="topnav-user">{user?.fullName}</span>
            <Link to="/" className="sidebar-toggle" title={t.backToRomaErp} aria-label={t.backToRomaErp} style={{ display: "inline-flex", alignItems: "center", justifyContent: "center" }}>
              <img src="/roma-logo.png" alt="" width={22} height={22} style={{ borderRadius: 6 }} />
            </Link>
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
                        <NavLink key={item.to} to={item.to} className="dash-app-tile" onClick={() => setOpenDropdown(null)}>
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
      <main className="topnav-content"><FreeExpiryBanner />{children}</main>
      <nav className="people-bottom-nav">
        {phoneTabs.map((tab) => {
          const active = tab.to ? location.pathname === tab.to : (tab.items ?? []).some((i) => location.pathname.startsWith(i.to));
          const cls = "people-bottom-tab" + (active || sheet === tab.key ? " active" : "");
          return tab.to ? (
            <NavLink key={tab.key} to={tab.to} className={cls}>{tab.icon}<span>{tab.label}</span></NavLink>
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
                <span style={{ fontSize: 13, alignSelf: "center" }}>{user?.fullName}</span>
                <button className="btn btn-secondary btn-sm" onClick={() => setLang(lang === "ar" ? "en" : "ar")}>{lang === "ar" ? "EN" : "AR"}</button>
                <button className="btn btn-secondary btn-sm" onClick={logout}>{t.logout}</button>
              </div>
            )}
          </div>
        </>
      )}
      <footer style={{ textAlign: "center", padding: "12px 0", fontSize: 12 }} className="text-muted">
        {t.poweredByRomaErpInventory}
      </footer>
    </div>
  );
}
