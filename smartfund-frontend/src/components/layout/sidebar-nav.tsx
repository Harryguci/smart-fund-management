"use client";

import { useEffect, useState } from "react";
import Image from "next/image";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useSession } from "next-auth/react";
import { usePermissions } from "@/lib/auth/permissions";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";
import type { Route } from "next";
import {
  LayoutDashboard,
  ArrowLeftRight,
  CirclePlus,
  Cog,
  ShieldAlert,
  Users,
  User,
  BadgeCheck,
  Wallet,
  BrainCircuit,
  LogOut,
  X,
  Banknote,
  CheckCheck,
  Fingerprint,
  Briefcase,
  LineChart,
  Calculator,
  ShieldCheck,
  History,
  Search,
  Zap,
  ChevronDown,
  ChevronRight,
  ScrollText,
  FileText,
  Bell,
  Megaphone,
  Building,
  Newspaper,
  type LucideIcon,
} from "lucide-react";
import { useMyUnreadNotificationCount } from "@/features/investor/queries/use-notifications";
import { useTranslations } from "next-intl";

type NavItem = {
  href: string;
  label: string;
  icon: LucideIcon;
  requiredPermission?: string;
};

type NavGroup = {
  label: string | null;
  items: NavItem[];
};

/** Re-enable when liquidation admin UI is production-ready. */
const LIQUIDATION_NAV_ENABLED = false;

/** Re-enable when cash flows admin UI is production-ready. */
const FLOWS_NAV_ENABLED = false;

const ADMIN_NAV: NavGroup[] = [
  {
    label: null,
    items: [{ href: "/admin", label: "Dashboard", icon: LayoutDashboard }],
  },
  {
    label: "Investor Management",
    items: [
      {
        href: "/admin/investors",
        label: "Investors",
        icon: Users,
        requiredPermission: "SmartFund.Investors.View",
      },
      {
        href: "/admin/wallets",
        label: "Wallet Search",
        icon: Wallet,
        requiredPermission: "SmartFund.Accounting.Flows",
      },
      {
        href: "/admin/investors/ekyc",
        label: "eKYC Processing",
        icon: Fingerprint,
        requiredPermission: "SmartFund.Investors.Ekyc",
      },
      {
        href: "/admin/investors/accounts",
        label: "Account Management",
        icon: User,
        requiredPermission: "SmartFund.Investors.Accounts",
      },
      {
        href: "/admin/iam/specialists",
        label: "Specialist applications",
        icon: BadgeCheck,
        requiredPermission: "SmartFund.Staffing.ApproveSpecialistRegistration",
      },
    ],
  },
  {
    label: "Portfolio & Trading",
    items: [
      {
        href: "/admin/funds",
        label: "Fund Portfolios",
        icon: Briefcase,
        requiredPermission: "SmartFund.Portfolio.Funds",
      },
      {
        href: "/admin/funds/portfolio",
        label: "Portfolio Holdings",
        icon: LineChart,
        requiredPermission: "SmartFund.Portfolio.Positions.View",
      },
      {
        href: "/admin/orders",
        label: "Order Management",
        icon: ArrowLeftRight,
        requiredPermission: "SmartFund.Portfolio.Orders",
      },
      ...(LIQUIDATION_NAV_ENABLED
        ? [
            {
              href: "/admin/liquidation",
              label: "Liquidation Plans",
              icon: Zap,
              requiredPermission: "SmartFund.Portfolio.Orders",
            },
          ]
        : []),
      {
        href: "/admin/market",
        label: "Market Data",
        icon: LineChart,
        requiredPermission: "SmartFund.Portfolio.Market",
      },
    ],
  },
  {
    label: "NAV & Accounting",
    items: [
      {
        href: "/admin/accounting/nav",
        label: "NAV Calculation",
        icon: Calculator,
        requiredPermission: "SmartFund.Accounting.Nav",
      },
      {
        href: "/admin/accounting/liabilities",
        label: "Debt & Payables",
        icon: Wallet,
        requiredPermission: "SmartFund.Accounting.Liabilities",
      },
      {
        href: "/admin/accounting/nav/reports",
        label: "NAV Reports",
        icon: ScrollText,
        requiredPermission: "SmartFund.Accounting.Reports",
      },
      {
        href: "/admin/accounting/reports",
        label: "Report Library",
        icon: FileText,
        requiredPermission: "SmartFund.Accounting.Reports",
      },
      {
        href: "/admin/accounting/appraisals",
        label: "Asset Appraisals",
        icon: Building,
        requiredPermission: "SmartFund.Accounting.Nav",
      },
      ...(FLOWS_NAV_ENABLED
        ? [
            {
              href: "/admin/flows",
              label: "Cash Flows",
              icon: Banknote,
              requiredPermission: "SmartFund.Accounting.Flows",
            },
          ]
        : []),
      {
        href: "/admin/payments",
        label: "Deposit Approvals",
        icon: CheckCheck,
        requiredPermission: "SmartFund.Accounting.Flows",
      },
      {
        href: "/admin/funds/certificates",
        label: "Fund Certificates",
        icon: ScrollText,
        requiredPermission: "SmartFund.Accounting.Flows",
      },
    ],
  },
  {
    label: "AI Intelligence",
    items: [
      {
        href: "/admin/ai/rag",
        label: "Financial RAG",
        icon: Search,
        requiredPermission: "SmartFund.AI.Rag",
      },
      {
        href: "/admin/ai/sentiment",
        label: "Market Sentiment",
        icon: Zap,
        requiredPermission: "SmartFund.AI.Sentiment",
      },
      {
        href: "/admin/ai/forecast",
        label: "Flow Forecast",
        icon: BrainCircuit,
        requiredPermission: "SmartFund.AI.Forecast",
      },
      {
        href: "/admin/news",
        label: "News Feed",
        icon: Newspaper,
      },
    ],
  },
  {
    label: "Compliance & Risk",
    items: [
      {
        href: "/admin/risk",
        label: "Risk Limits",
        icon: ShieldCheck,
        requiredPermission: "SmartFund.Compliance.Risk",
      },
      {
        href: "/admin/audit",
        label: "Audit Trails",
        icon: History,
        requiredPermission: "SmartFund.Compliance.Audit",
      },
      {
        href: "/admin/risk/alerts",
        label: "Risk Alerts",
        icon: ShieldAlert,
        requiredPermission: "SmartFund.Compliance.Alerts",
      },
      {
        href: "/admin/notifications",
        label: "Notifications",
        icon: Bell,
        requiredPermission: "SmartFund.Notifications.Admin",
      },
      {
        href: "/admin/notifications/broadcast",
        label: "Broadcast",
        icon: Megaphone,
        requiredPermission: "SmartFund.Notifications.Admin",
      },
    ],
  },
  {
    label: "System Settings",
    items: [
      {
        href: "/admin/settings/market-data",
        label: "Market Data Sync",
        icon: Cog,
        requiredPermission: "SmartFund.Portfolio.Market",
      },
    ],
  },
];

const INVESTOR_NAV_GROUPS: NavGroup[] = [
  {
    label: "Overview",
    items: [
      { href: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
      { href: "/certificates", label: "My Portfolio", icon: Briefcase },
      { href: "/reports", label: "Reports", icon: FileText },
    ],
  },
  {
    label: "Transactions",
    items: [
      { href: "/deposit", label: "Deposit", icon: Banknote },
      {
        href: "/certificates/request",
        label: "New Investment",
        icon: CirclePlus,
      },
      { href: "/balances", label: "Balances & History", icon: Wallet },
    ],
  },
  {
    label: "Account",
    items: [
      { href: "/profile", label: "My Profile", icon: User },
      {
        href: "/notifications",
        label: "Notifications",
        icon: Bell,
        requiredPermission: "SmartFund.Notifications.View",
      },
    ],
  },
  {
    label: "Insights",
    items: [
      { href: "/sentiment", label: "Market Sentiment", icon: BrainCircuit },
      { href: "/news", label: "News", icon: Newspaper },
    ],
  },
];

type SidebarNavProps = {
  role: "admin" | "investor";
  isOpen?: boolean;
  onClose?: () => void;
};

export function SidebarNav({ role, isOpen, onClose }: SidebarNavProps) {
  const pathname = usePathname();
  const { data: session } = useSession();
  const t = useTranslations("Sidebar");
  const translateGroupLabel = (label: string | null) => {
    switch (label) {
      case "Investor Management":
        return t("admin.groups.investorManagement");
      case "Portfolio & Trading":
        return t("admin.groups.portfolioTrading");
      case "NAV & Accounting":
        return t("admin.groups.navAccounting");
      case "AI Intelligence":
        return t("admin.groups.aiIntelligence");
      case "Compliance & Risk":
        return t("admin.groups.complianceRisk");
      case "System Settings":
        return t("admin.groups.systemSettings");
      case "Overview":
        return t("investor.groups.overview");
      case "Transactions":
        return t("investor.groups.transactions");
      case "Account":
        return t("investor.groups.account");
      case "Insights":
        return t("investor.groups.insights");
      default:
        return label;
    }
  };
  const translateItemLabel = (href: string, label: string) => {
    const keyMap: Record<string, string> = {
      "/admin": "admin.items.dashboard",
      "/admin/investors": "admin.items.investors",
      "/admin/wallets": "admin.items.walletSearch",
      "/admin/investors/ekyc": "admin.items.ekycProcessing",
      "/admin/investors/accounts": "admin.items.accountManagement",
      "/admin/iam/specialists": "admin.items.specialistApplications",
      "/admin/funds": "admin.items.fundPortfolios",
      "/admin/funds/portfolio": "admin.items.portfolioHoldings",
      "/admin/orders": "admin.items.orderManagement",
      "/admin/liquidation": "admin.items.liquidationPlans",
      "/admin/market": "admin.items.marketData",
      "/admin/accounting/nav": "admin.items.navCalculation",
      "/admin/accounting/liabilities": "admin.items.debtPayables",
      "/admin/accounting/nav/reports": "admin.items.navReports",
      "/admin/accounting/reports": "admin.items.reportLibrary",
      "/admin/accounting/appraisals": "admin.items.assetAppraisals",
      "/admin/flows": "admin.items.cashFlows",
      "/admin/payments": "admin.items.depositApprovals",
      "/admin/funds/certificates": "admin.items.fundCertificates",
      "/admin/ai/rag": "admin.items.financialRag",
      "/admin/ai/sentiment": "admin.items.marketSentiment",
      "/admin/ai/forecast": "admin.items.flowForecast",
      "/admin/news": "admin.items.newsFeed",
      "/admin/risk": "admin.items.riskLimits",
      "/admin/audit": "admin.items.auditTrails",
      "/admin/risk/alerts": "admin.items.riskAlerts",
      "/admin/notifications": "admin.items.notifications",
      "/admin/notifications/broadcast": "admin.items.broadcast",
      "/admin/settings/market-data": "admin.items.marketDataSync",
      "/dashboard": "investor.items.dashboard",
      "/certificates": "investor.items.myPortfolio",
      "/reports": "investor.items.reports",
      "/deposit": "investor.items.deposit",
      "/certificates/request": "investor.items.newInvestment",
      "/balances": "investor.items.balancesHistory",
      "/profile": "investor.items.myProfile",
      "/notifications": "investor.items.notifications",
      "/sentiment": "investor.items.marketSentiment",
      "/news": "investor.items.news",
    };
    const key = keyMap[href];
    return key ? t(key) : label;
  };

  const brandTitle = t("brandTitle");
  const brandSubtitle = role === "admin" ? t("brandSubtitleAdmin") : t("brandSubtitleInvestor");
  const switchPortalLabel =
    role === "admin" ? t("switchInvestorPortal") : t("switchAdminConsole");
  const switchPortalHref: Route = role === "admin" ? "/dashboard" : "/admin";

  const { hasPermission } = usePermissions();
  const unread = useMyUnreadNotificationCount();
  const sessionRoles = (session?.user as { roles?: string[] } | undefined)
    ?.roles;
  const showPortalSwitch =
    role === "admin" || canAccessAdminConsole(sessionRoles);

  const userName = session?.user?.name || session?.user.email || "N/A";
  const userTitle = role === "admin" ? t("userTitleAdmin") : t("userTitleInvestor");
  const userInitials =
    userName
      .split(" ")
      .map((part) => part[0])
      .join("")
      .toUpperCase()
      .slice(0, 2) || "SV";

  const [expandedGroups, setExpandedGroups] = useState<Record<string, boolean>>(
    {},
  );

  const isActive = (href: string) => {
    if (href === "/admin" || href === "/dashboard") {
      return pathname === href;
    }
    if (href === "/admin/accounting/nav" || href === "/admin/accounting/liabilities") {
      return pathname === href;
    }
    return pathname.startsWith(href);
  };

  // Expand groups that contain an active item.
  useEffect(() => {
    const navGroups = role === "admin" ? ADMIN_NAV : INVESTOR_NAV_GROUPS;
    const initialExpanded: Record<string, boolean> = {};
    navGroups.forEach((group) => {
      if (group.label && group.items.some((item) => isActive(item.href))) {
        initialExpanded[group.label] = true;
      }
    });
    setExpandedGroups(initialExpanded);
    // Only re-expand when route/role changes.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pathname, role]);

  const toggleGroup = (label: string) => {
    setExpandedGroups((prev: Record<string, boolean>) => ({
      ...prev,
      [label]: !prev[label],
    }));
  };

  const activeNavGroups = role === "admin" ? ADMIN_NAV : INVESTOR_NAV_GROUPS;

  return (
    <>
      <div
        className={`mg-sidebar-overlay ${isOpen ? "visible" : ""}`}
        onClick={onClose}
      />

      <aside className={`mg-sidebar ${isOpen ? "open" : ""}`}>
        <div className="px-5 pt-5 pb-4 flex items-center justify-between">
          <div className="flex min-w-0 items-center gap-3">
            <div className="flex h-11 w-11 shrink-0 items-center justify-center overflow-hidden rounded-[10px] bg-white shadow-[0_4px_14px_rgba(0,0,0,0.12)] ring-1 ring-black/5 dark:ring-white/10">
              <Image
                src="/record.png"
                alt={t("brandLogoAlt")}
                width={88}
                height={88}
                className="h-full w-full object-contain p-1"
                priority
              />
            </div>
            <div className="min-w-0">
              <div className="text-[var(--mg-text-primary)] font-bold leading-none tracking-tight text-[15px]">
                {brandTitle}
              </div>
              <div className="text-[10px] text-[var(--mg-text-muted)] mt-1 font-semibold uppercase tracking-[0.12em]">
                {brandSubtitle}
              </div>
            </div>
          </div>

          <button
            onClick={onClose}
            className="lg:hidden p-2 rounded-lg text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] transition-colors cursor-pointer focus:outline-none"
            aria-label={t("closeMenu")}
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <hr className="mg-divider mx-4 mt-0 mb-3 opacity-80" />

        <nav className="flex-1 px-2 pb-4 space-y-2 overflow-y-auto custom-scrollbar overflow-x-hidden">
          {activeNavGroups.map((group, idx) => {
            const filteredItems = group.items.filter((item) => {
              if (!item.requiredPermission) return true;
              if (item.href === "/admin/accounting/liabilities") {
                return (
                  hasPermission("SmartFund.Accounting.Liabilities") ||
                  hasPermission("SmartFund.Accounting.Nav")
                );
              }
              return hasPermission(item.requiredPermission);
            });

            if (filteredItems.length === 0) return null;

            const isExpanded = !group.label || expandedGroups[group.label];

            return (
              <div key={idx} className="space-y-1">
                {group.label && (
                  <button
                    onClick={() => toggleGroup(group.label!)}
                    className="w-full flex items-center justify-between px-4 py-2 text-[10px] font-semibold text-[var(--mg-text-muted)] uppercase tracking-[0.12em] hover:text-[var(--mg-text-secondary)] transition-colors group/header"
                  >
                    <span className="border-b border-transparent group-hover/header:border-[var(--mg-border-ghost)] pb-0.5 transition-all">
                      {translateGroupLabel(group.label)}
                    </span>
                    {isExpanded ? (
                      <ChevronDown size={12} className="opacity-50" />
                    ) : (
                      <ChevronRight size={12} className="opacity-50" />
                    )}
                  </button>
                )}
                <div
                  className={`space-y-1 overflow-hidden transition-all duration-300 ease-in-out ${
                    isExpanded
                      ? "max-h-[500px] opacity-100"
                      : "max-h-0 opacity-0 pointer-events-none"
                  }`}
                >
                  {filteredItems.map((item) => {
                    const Icon = item.icon;
                    const active = isActive(item.href);
                    return (
                      <Link
                        key={item.href}
                        href={item.href as Route}
                        className={`mg-nav-item ${active ? "active text-[var(--mg-accent-start)]" : "text-[var(--mg-text-secondary)]"} ${group.label ? "ml-2" : ""}`}
                        onClick={onClose}
                      >
                        <Icon
                          size={18}
                          strokeWidth={active ? 2.5 : 2}
                          className={`transition-all duration-200 ${active ? "scale-[1.06] drop-shadow-[0_0_8px_var(--mg-accent-glow)]" : ""}`}
                        />
                        <span className="flex-1 truncate">{translateItemLabel(item.href, item.label)}</span>
                        {(item.href === "/notifications" ||
                          item.href.endsWith("/notifications")) &&
                          (unread.data?.unreadCount ?? 0) > 0 && (
                            <span className="mg-nav-notification-dot" />
                          )}
                      </Link>
                    );
                  })}
                </div>
              </div>
            );
          })}
        </nav>

        <div className="p-4 mt-auto border-t border-[var(--mg-border-ghost)] space-y-2">
          {showPortalSwitch && (
            <Link
              href={switchPortalHref}
              className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)] rounded-xl transition-all group"
              onClick={onClose}
            >
              <ArrowLeftRight
                size={15}
                className="group-hover:rotate-180 transition-transform duration-500"
              />
              <span>{switchPortalLabel}</span>
            </Link>
          )}

          <Link
            href={"/auth/signout" as Route}
            className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-[var(--mg-danger)] hover:bg-red-500/10 rounded-xl transition-all"
            onClick={onClose}
          >
            <LogOut size={15} />
            <span>{t("signOut")}</span>
          </Link>

          <div className="mt-2 px-3 py-2 rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-surface)] flex items-center gap-3">
            <div className="w-8 h-8 rounded-full bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] flex items-center justify-center text-[11px] font-bold text-[var(--mg-text-inverse)]">
              {userInitials}
            </div>
            <div className="min-w-0">
              <p className="text-xs font-semibold text-[var(--mg-text-primary)] truncate m-0">
                {userName}
              </p>
              <p className="text-[10px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)] truncate m-0">
                {userTitle}
              </p>
            </div>
          </div>
        </div>
      </aside>
    </>
  );
}
