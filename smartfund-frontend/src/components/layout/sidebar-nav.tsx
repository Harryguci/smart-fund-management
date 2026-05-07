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
  Bell,
  Megaphone,
  Building,
  Newspaper,
  type LucideIcon,
} from "lucide-react";
import { useMyUnreadNotificationCount } from "@/features/investor/queries/use-notifications";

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
      {
        href: "/admin/liquidation",
        label: "Liquidation Plans",
        icon: Zap,
        requiredPermission: "SmartFund.Portfolio.Orders",
      },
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
        href: "/admin/accounting/appraisals",
        label: "Asset Appraisals",
        icon: Building,
        requiredPermission: "SmartFund.Accounting.Nav",
      },
      {
        href: "/admin/flows",
        label: "Cash Flows",
        icon: Banknote,
        requiredPermission: "SmartFund.Accounting.Flows",
      },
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

const INVESTOR_NAV: NavItem[] = [
  { href: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { href: "/certificates", label: "My Investments", icon: Briefcase },
  { href: "/certificates/request", label: "New Investment", icon: CirclePlus },
  { href: "/profile", label: "My Profile", icon: User },
  { href: "/deposit", label: "Deposit", icon: Banknote },
  { href: "/ekyc", label: "eKYC", icon: BadgeCheck },
  { href: "/balances", label: "Balances", icon: Wallet },
  { href: "/sentiment", label: "Sentiment", icon: BrainCircuit },
  { href: "/news", label: "News", icon: Newspaper },
  {
    href: "/notifications",
    label: "Notifications",
    icon: Bell,
    requiredPermission: "SmartFund.Notifications.View",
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

  const brandTitle = "SmartFund";
  const brandSubtitle = role === "admin" ? "Admin Console" : "Investor Portal";
  const switchPortalLabel =
    role === "admin" ? "Investor Portal" : "Admin Console";
  const switchPortalHref: Route = role === "admin" ? "/dashboard" : "/admin";

  const { hasPermission } = usePermissions();
  const unread = useMyUnreadNotificationCount();
  const sessionRoles = (session?.user as { roles?: string[] } | undefined)
    ?.roles;
  const showPortalSwitch =
    role === "admin" || canAccessAdminConsole(sessionRoles);

  const userName = session?.user?.name || session?.user.email || "N/A";
  const userTitle = role === "admin" ? "Senior Fund Manager" : "Investor";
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
    return pathname.startsWith(href);
  };

  // Expand groups that contain an active item.
  useEffect(() => {
    if (role === "admin") {
      const initialExpanded: Record<string, boolean> = {};
      ADMIN_NAV.forEach((group) => {
        if (group.label && group.items.some((item) => isActive(item.href))) {
          initialExpanded[group.label] = true;
        }
      });
      setExpandedGroups(initialExpanded);
    }
    // Only re-expand when route/role changes.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pathname, role]);

  const toggleGroup = (label: string) => {
    setExpandedGroups((prev: Record<string, boolean>) => ({
      ...prev,
      [label]: !prev[label],
    }));
  };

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
                alt="Record Tech & AI Solutions"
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
            aria-label="Close menu"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <hr className="mg-divider mx-4 mt-0 mb-3 opacity-80" />

        <nav className="flex-1 px-2 pb-4 space-y-2 overflow-y-auto custom-scrollbar overflow-x-hidden">
          {role === "admin" ? (
            (ADMIN_NAV as NavGroup[]).map((group, idx) => {
              const filteredItems = group.items.filter(
                (item) =>
                  !item.requiredPermission ||
                  hasPermission(item.requiredPermission),
              );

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
                        {group.label}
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
                          <span className="flex-1 truncate">{item.label}</span>
                          {item.href.endsWith("/notifications") &&
                            (unread.data?.unreadCount ?? 0) > 0 && (
                              <span className="mg-nav-notification-dot" />
                            )}
                        </Link>
                      );
                    })}
                  </div>
                </div>
              );
            })
          ) : (
            <div className="space-y-1">
              {(INVESTOR_NAV as NavItem[])
                .filter(
                  (item) =>
                    !item.requiredPermission ||
                    hasPermission(item.requiredPermission),
                )
                .map((item) => {
                  const Icon = item.icon;
                  const active = isActive(item.href);
                  return (
                    <Link
                      key={item.href}
                      href={item.href as Route}
                      className={`mg-nav-item ${active ? "active text-[var(--mg-accent-start)]" : "text-[var(--mg-text-secondary)]"}`}
                      onClick={onClose}
                    >
                      <Icon
                        size={18}
                        strokeWidth={active ? 2.5 : 2}
                        className={`transition-all duration-200 ${active ? "scale-110 drop-shadow-[0_0_8px_var(--mg-accent-glow)]" : ""}`}
                      />
                      <span className="flex-1">{item.label}</span>
                      {item.href === "/notifications" &&
                        (unread.data?.unreadCount ?? 0) > 0 && (
                          <span className="mg-nav-notification-dot" />
                        )}
                    </Link>
                  );
                })}
            </div>
          )}
        </nav>

        <div className="p-4 mt-auto border-t border-[var(--mg-border-ghost)] space-y-2">
          <button
            type="button"
            className="w-full inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-[10px] bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)] text-sm font-semibold hover:opacity-95 transition-opacity"
          >
            <CirclePlus size={16} />
            New Transaction
          </button>

          <Link
            href={"/admin/iam/roles" as Route}
            className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)] rounded-xl transition-all"
            onClick={onClose}
          >
            <Cog size={15} />
            <span>Settings</span>
          </Link>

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
            <span>Sign out</span>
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
