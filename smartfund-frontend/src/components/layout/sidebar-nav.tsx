"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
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
  type LucideIcon,
} from "lucide-react";

type NavItem = {
  href: string;
  label: string;
  icon: LucideIcon;
};

const ADMIN_NAV: NavItem[] = [
  { href: "/admin",           label: "Dashboard",  icon: LayoutDashboard },
  { href: "/admin/funds",     label: "Funds",       icon: TrendingUp },
  { href: "/admin/flows",     label: "Cash Flows",  icon: ArrowLeftRight },
  { href: "/admin/risk",      label: "Risk",        icon: ShieldAlert },
  { href: "/admin/audit",     label: "Audit Log",   icon: ClipboardList },
  { href: "/admin/investors", label: "Investors",   icon: Users },
];

const INVESTOR_NAV: NavItem[] = [
  { href: "/dashboard", label: "Dashboard",  icon: LayoutDashboard },
  { href: "/profile",   label: "My Profile", icon: User },
  { href: "/ekyc",      label: "eKYC",        icon: BadgeCheck },
  { href: "/balances",  label: "Balances",    icon: Wallet },
  { href: "/sentiment", label: "Sentiment",   icon: BrainCircuit },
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
  const switchPortalLabel = role === "admin" ? "Investor Portal" : "Admin Console";
  const switchPortalHref: Route = role === "admin" ? "/dashboard" : "/admin";

  const isActive = (href: string) => {
    if (href === "/admin" || href === "/dashboard") {
      return pathname === href;
    }
    return pathname.startsWith(href);
  };

  return (
    <>
      <div 
        className={`mg-sidebar-overlay ${isOpen ? 'visible' : ''}`}
        onClick={onClose}
      />

      <aside className={`mg-sidebar ${isOpen ? 'open' : ''}`}>
        <div className="p-6 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-[12px] bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] flex items-center justify-center text-white font-bold text-lg shadow-[0_4px_16px_var(--mg-accent-glow)] flex-shrink-0">
              SF
            </div>
            <div>
              <div className="text-white font-bold leading-none tracking-tight text-[15px]">{brandTitle}</div>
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

        <nav className="flex-1 px-2 space-y-1">
          {items.map((item) => {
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
                  className={`transition-all duration-200 ${active ? 'scale-110 drop-shadow-[0_0_8px_var(--mg-accent-glow)]' : ''}`}
                />
                <span className="flex-1">{item.label}</span>
              </Link>
            );
          })}
        </nav>

        <div className="p-4 mt-auto border-t border-white/5 space-y-1">
          <Link
            href={switchPortalHref}
            className="flex items-center gap-3 px-4 py-2 text-sm text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-white/5 rounded-xl transition-all group"
            onClick={onClose}
          >
            <ArrowLeftRight size={15} className="group-hover:rotate-180 transition-transform duration-500" />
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
