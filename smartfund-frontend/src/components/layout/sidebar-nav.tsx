"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useSession } from "next-auth/react";
import { usePermissions } from "@/lib/auth/permissions";
import type { Route } from "next";
import {
  LayoutDashboard,
  TrendingUp,
  ArrowLeftRight,
  ShieldAlert,
  ClipboardList,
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
  Sparkles,
  Search,
  Zap,
  ChevronDown,
  ChevronRight,
  ScrollText,
  type LucideIcon,
} from "lucide-react";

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
    items: [
      { href: "/admin", label: "Dashboard", icon: LayoutDashboard },
    ],
  },
  {
    label: "Investor Management",
    items: [
      { href: "/admin/investors", label: "Investors", icon: Users, requiredPermission: "SmartFund.Investors.View" },
      { href: "/admin/investors/ekyc", label: "eKYC Processing", icon: Fingerprint, requiredPermission: "SmartFund.Investors.Ekyc" },
      { href: "/admin/investors/accounts", label: "Account Management", icon: User, requiredPermission: "SmartFund.Investors.Accounts" },
    ],
  },
  {
    label: "Portfolio & Trading",
    items: [
      { href: "/admin/funds", label: "Fund Portfolios", icon: Briefcase, requiredPermission: "SmartFund.Portfolio.Funds" },
      { href: "/admin/orders", label: "Order Management", icon: ArrowLeftRight, requiredPermission: "SmartFund.Portfolio.Orders" },
      { href: "/admin/market", label: "Market Data", icon: LineChart, requiredPermission: "SmartFund.Portfolio.Market" },
    ],
  },
  {
    label: "NAV & Accounting",
    items: [
      { href: "/admin/nav", label: "NAV Calculation", icon: Calculator, requiredPermission: "SmartFund.Accounting.Nav" },
      { href: "/admin/flows", label: "Cash Flows", icon: Banknote, requiredPermission: "SmartFund.Accounting.Flows" },
      { href: "/admin/payments", label: "Deposit Approvals", icon: CheckCheck, requiredPermission: "SmartFund.Accounting.Flows" },
      { href: "/admin/funds/certificates", label: "Fund Certificates", icon: ScrollText, requiredPermission: "SmartFund.Accounting.Flows" },
    ],
  },
  {
    label: "AI Intelligence",
    items: [
      { href: "/admin/ai/rag", label: "Financial RAG", icon: Search, requiredPermission: "SmartFund.AI.Rag" },
      { href: "/admin/ai/sentiment", label: "Market Sentiment", icon: Zap, requiredPermission: "SmartFund.AI.Sentiment" },
      { href: "/admin/ai/forecast", label: "Flow Forecast", icon: BrainCircuit, requiredPermission: "SmartFund.AI.Forecast" },
    ],
  },
  {
    label: "Compliance & Risk",
    items: [
      { href: "/admin/risk", label: "Risk Limits", icon: ShieldCheck, requiredPermission: "SmartFund.Compliance.Risk" },
      { href: "/admin/audit", label: "Audit Trails", icon: History, requiredPermission: "SmartFund.Compliance.Audit" },
      { href: "/admin/risk/alerts", label: "Risk Alerts", icon: ShieldAlert, requiredPermission: "SmartFund.Compliance.Alerts" },
      { href: "/admin/iam/roles", label: "Roles & Permissions", icon: ShieldCheck, requiredPermission: "SmartFund.Compliance.Risk" },
    ],
  },
];

const INVESTOR_NAV: NavItem[] = [
  { href: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { href: "/profile", label: "My Profile", icon: User },
  { href: "/deposit", label: "Deposit", icon: Banknote },
  { href: "/ekyc", label: "eKYC", icon: BadgeCheck },
  { href: "/balances", label: "Balances", icon: Wallet },
  { href: "/sentiment", label: "Sentiment", icon: BrainCircuit },
];

type SidebarNavProps = {
  role: "admin" | "investor";
  isOpen?: boolean;
  onClose?: () => void;
};

export function SidebarNav({ role, isOpen, onClose }: SidebarNavProps) {
  const pathname = usePathname();

  const items = role === "admin" ? ADMIN_NAV : INVESTOR_NAV;
  const brandTitle = "SmartFund";
  const brandSubtitle = role === "admin" ? "Admin Console" : "Investor Portal";
  const switchPortalLabel =
    role === "admin" ? "Investor Portal" : "Admin Console";
  const switchPortalHref: Route = role === "admin" ? "/dashboard" : "/admin";

  const { hasPermission, isLoading: isLoadingPermissions } = usePermissions();

  const [expandedGroups, setExpandedGroups] = useState<Record<string, boolean>>({});

  const isActive = (href: string) => {
    if (href === "/admin" || href === "/dashboard") {
      return pathname === href;
    }
    return pathname.startsWith(href);
  };

  // Expand groups that contain an active item
  useState(() => {
    if (role === "admin") {
      const initialExpanded: Record<string, boolean> = {};
      ADMIN_NAV.forEach((group) => {
        if (group.label && group.items.some((item) => isActive(item.href))) {
          initialExpanded[group.label] = true;
        }
      });
      setExpandedGroups(initialExpanded);
    }
  });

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
        <div className="p-6 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-[12px] bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] flex items-center justify-center text-white font-bold text-lg shadow-[0_4px_16px_var(--mg-accent-glow)] flex-shrink-0">
              SF
            </div>
            <div>
              <div className="text-white font-bold leading-none tracking-tight text-[15px]">
                {brandTitle}
              </div>
              <div className="text-[11px] text-[var(--mg-text-muted)] mt-1 font-semibold uppercase tracking-wider">
                {brandSubtitle}
              </div>
            </div>
          </div>

          <button
            onClick={onClose}
            className="lg:hidden p-2 text-[var(--mg-text-secondary)] hover:text-white transition-colors cursor-pointer focus:outline-none"
            aria-label="Close menu"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <hr className="mg-divider mx-4 mt-0 mb-4 opacity-50" />

        <nav className="flex-1 px-2 space-y-2 overflow-y-auto custom-scrollbar overflow-x-hidden">
          {role === "admin" ? (
            (ADMIN_NAV as NavGroup[]).map((group, idx) => {
              const filteredItems = group.items.filter(item => 
                !item.requiredPermission || hasPermission(item.requiredPermission)
              );

              if (filteredItems.length === 0) return null;

              const isGroupExpandable = !!group.label;
              const isExpanded = !group.label || expandedGroups[group.label];
              
              return (
                <div key={idx} className="space-y-1">
                  {group.label && (
                    <button
                      onClick={() => toggleGroup(group.label!)}
                      className="w-full flex items-center justify-between px-4 py-2 text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.1em] hover:text-[var(--mg-text-secondary)] transition-colors group/header"
                    >
                      <span className="border-b border-transparent group-hover/header:border-white/10 pb-0.5 transition-all">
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
                      isExpanded ? "max-h-[500px] opacity-100" : "max-h-0 opacity-0 pointer-events-none"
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
                            className={`transition-all duration-200 ${active ? "scale-110 drop-shadow-[0_0_8px_var(--mg-accent-glow)]" : ""}`}
                          />
                          <span className="flex-1 truncate">{item.label}</span>
                        </Link>
                      );
                    })}
                  </div>
                </div>
              );
            })
          ) : (
            <div className="space-y-1">
              {(INVESTOR_NAV as NavItem[]).map((item) => {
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
                  </Link>
                );
              })}
            </div>
          )}
        </nav>

        <div className="p-4 mt-auto border-t border-white/5 space-y-1">
          <Link
            href={switchPortalHref}
            className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-white/5 rounded-xl transition-all group"
            onClick={onClose}
          >
            <ArrowLeftRight
              size={15}
              className="group-hover:rotate-180 transition-transform duration-500"
            />
            <span>{switchPortalLabel}</span>
          </Link>

          <Link
            href={"/auth/signout" as Route}
            className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-red-500 hover:bg-red-500/10 rounded-xl transition-all"
            onClick={onClose}
          >
            <LogOut size={15} />
            <span>Sign out</span>
          </Link>
        </div>
      </aside>
    </>
  );
}
