import UpgradeHint from "./UpgradeHint";
import FreeExpiryBanner from "./FreeExpiryBanner";
import HelpButton from "./HelpButton";
import TableScrollHint from "./TableScrollHint";
import FeedbackButton from "./FeedbackButton";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link, NavLink, useLocation } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { useTheme } from "../context/ThemeContext";
import { useLanguage } from "../i18n/LanguageContext";
import { usePortalManifest } from "../utils/pwa";
import { IconCart, IconCalendar, IconGrid, IconStar, IconBook, IconTruck, IconSwap, IconRefresh, IconClock, IconSun, IconMoon, IconMenuToggle, IconBox, IconArchive, IconCheck, IconTrendDown, IconBarChart } from "./icons";

/// <summary>A distinct-branded shell for the restaurant/POS pages — same components, same data, same
/// login as the existing /restaurant/* section — just its own accent color and name ("ROMA Restaurant")
/// so it reads as its own product, the same treatment PeopleLayout gives the HR module.</summary>
export default function RestaurantPortalLayout({ children }: { children: ReactNode }) {
  const { user, logout } = useAuth();
  const { t, lang, setLang } = useLanguage();
  const { theme, toggleTheme } = useTheme();
  usePortalManifest("restaurant");
  const location = useLocation();
  const navRef = useRef<HTMLDivElement>(null);
  const [openDropdown, setOpenDropdown] = useState<string | null>(null);
  const hoverOpenedAt = useRef(0);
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
    { to: "/restaurant-portal/reservations", label: t.nav.restaurantReservations, icon: <IconCalendar /> },
    { to: "/restaurant-portal/tables", label: t.nav.restaurantTables, icon: <IconGrid /> },
    { to: "/restaurant-portal/loyalty", label: t.nav.restaurantLoyalty, icon: <IconStar /> },
    { to: "/restaurant-portal/menu", label: t.nav.restaurantMenu, icon: <IconBook /> },
    { to: "/restaurant-portal/kitchen", label: t.nav.kitchenDisplay, icon: <IconClock /> },
    { to: "/restaurant-portal/purchase-receiving", label: t.restaurant.purchaseReceivingTitle, icon: <IconTruck /> },
    { to: "/restaurant-portal/delivery-reconciliation", label: t.inventory.deliveryReconciliationTitle, icon: <IconSwap /> },
    { to: "/restaurant-portal/delivery-platforms", label: t.restaurant.deliveryPlatformsTitle, icon: <IconRefresh /> },
  ];

  // Inventory is part of the restaurant/POS product: its screens sit here, in the same page, under their own heading.
  const inventoryLinks: NavItem[] = [
    { to: "/restaurant-portal/inventory/items", label: t.nav.items, icon: <IconBox /> },
    { to: "/restaurant-portal/inventory/warehouses", label: t.nav.warehouses, icon: <IconArchive /> },
    { to: "/restaurant-portal/inventory/transfers", label: t.nav.stockTransfers, icon: <IconSwap /> },
    { to: "/restaurant-portal/inventory/adjustments", label: t.nav.stockAdjustments, icon: <IconSwap /> },
    { to: "/restaurant-portal/inventory/warehouse-stock", label: t.nav.warehouseStock, icon: <IconArchive /> },
    { to: "/restaurant-portal/inventory/branch-minimums", label: t.nav.branchMinimums, icon: <IconArchive /> },
    { to: "/restaurant-portal/inventory/movements", label: t.nav.stockMovements, icon: <IconSwap /> },
    { to: "/restaurant-portal/inventory/physical-stock-counts", label: t.inventory.physicalStockCountsTitle, icon: <IconCheck /> },
    { to: "/restaurant-portal/inventory/waste-entries", label: t.inventory.wasteEntriesTitle, icon: <IconTrendDown /> },
    { to: "/restaurant-portal/inventory/manufacturing", label: t.inventory.manufacturingTitle, icon: <IconRefresh /> },
    { to: "/restaurant-portal/inventory/expiring-stock", label: t.inventory.expiringStockTitle, icon: <IconClock /> },
    { to: "/restaurant-portal/inventory/reports/stock-valuation", label: t.inventory.stockValuationTitle, icon: <IconBarChart /> },
    { to: "/restaurant-portal/inventory/reports/reorder-suggestions", label: t.inventory.reorderSuggestionsTitle, icon: <IconBarChart /> },
    { to: "/restaurant-portal/inventory/reports/movement-analysis", label: t.inventory.inventoryReports, icon: <IconBarChart /> },
    { to: "/restaurant-portal/inventory/reports/waste-analysis", label: t.inventory.wasteAnalysisTitle, icon: <IconBarChart /> },
  ];

  const ar = lang === "ar";
  const posItem: NavItem = { to: "/restaurant/pos", label: t.nav.restaurantPos, icon: <IconCart /> };
  const byTo = (list: NavItem[], ...paths: string[]) => list.filter((l) => paths.some((p) => l.to.endsWith(p)));
  const floor = byTo(links, "/reservations", "/tables", "/loyalty");
  const menuKitchen = [...byTo(links, "/menu", "/kitchen"), posItem];
  const receiving = byTo(links, "/purchase-receiving", "/delivery-reconciliation", "/delivery-platforms");
  const stock = inventoryLinks.filter((l) => !l.to.includes("/reports/"));
  const stockReports = inventoryLinks.filter((l) => l.to.includes("/reports/"));
  const groups: { section: string; items: NavItem[] }[] = [
    { section: ar ? "الصالة" : "Dining", items: floor },
    { section: ar ? "المنيو والمطبخ" : "Menu & kitchen", items: menuKitchen },
    { section: ar ? "الاستلام والتوصيل" : "Receiving & delivery", items: receiving },
    { section: t.nav.inventory, items: stock },
    { section: ar ? "تقارير المخزون" : "Stock reports", items: stockReports },
    ...(user?.roles.includes("Admin")
      ? [{ section: ar ? "الشركة" : "Company", items: [
          { to: "/restaurant-portal/company-profile", label: ar ? "بيانات الشركة" : "Company profile", icon: <IconBook /> } as NavItem,
          { to: "/my-subscription", label: t.mySubscription.title, icon: <IconRefresh /> } as NavItem,
        ] }]
      : []),
  ];
  const activeSection = groups.find((g) => g.items.some((i) => location.pathname.startsWith(i.to)))?.section ?? null;

  // On a phone it works like an app: a bar at the bottom with a few groups; each opens a sheet of icons.
  const phoneTabs: { key: string; label: string; icon: ReactNode; to?: string; items?: NavItem[] }[] = [
    { key: "pos", label: t.nav.restaurantPos, icon: <IconCart />, to: "/restaurant/pos" },
    { key: "floor", label: groups[0].section, icon: <IconCalendar />, items: floor },
    { key: "menu", label: groups[1].section, icon: <IconBook />, items: byTo(links, "/menu", "/kitchen") },
    { key: "stock", label: t.nav.inventory, icon: <IconBox />, items: inventoryLinks },
    { key: "more", label: ar ? "المزيد" : "More", icon: <IconMenuToggle collapsed />, items: receiving },
  ];
  const openTab = phoneTabs.find((x) => x.key === sheet);

  return (
    <div className="topnav-shell people-shell restaurant-theme">
      <header className="topnav-header">
        <div className="topnav-brand-row">
          <span className="brand-text">{t.restaurantAppName}</span>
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
      <main className="topnav-content"><FreeExpiryBanner /><UpgradeHint />{children}</main>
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
                <button className="btn btn-secondary btn-sm" onClick={() => setLang(lang === "ar" ? "en" : "ar")}>{lang === "ar" ? "EN" : "AR"}</button>
                <button className="btn btn-secondary btn-sm" onClick={logout}>{t.logout}</button>
              </div>
            )}
          </div>
        </>
      )}
      <footer style={{ textAlign: "center", padding: "12px 0", fontSize: 12 }} className="text-muted">
        {t.poweredByRomaErpRestaurant}
      </footer>
    </div>
  );
}
