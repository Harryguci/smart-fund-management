"use client";

import { usePathname } from "next/navigation";
import { useSession } from "next-auth/react";
import { Menu } from "lucide-react";

type TopBarProps = {
  pageTitle?: string;
  userRole?: string;
  onMenuClick?: () => void;
};

/** Derives a human-readable page title from the current URL path */
function deriveTitle(pathname: string): string {
  const segments = pathname.split("/").filter(Boolean);
  if (segments.length === 0) return "Home";

  // Skip role prefix segments
  const skip = ["admin", "(admin)", "(protected)"];
  const meaningful = segments.filter((s) => !skip.includes(s));

  if (meaningful.length === 0) {
    if (segments.includes("admin")) return "Admin Dashboard";
    return "Dashboard";
  }

  const last = meaningful[meaningful.length - 1];

  const labelMap: Record<string, string> = {
    dashboard: "Dashboard",
    funds: "Funds",
    flows: "Cash Flows",
    risk: "Risk Monitor",
    audit: "Audit Log",
    investors: "Investors",
    profile: "My Profile",
    ekyc: "eKYC Verification",
    balances: "Balances",
    sentiment: "Market Sentiment",
    "bank-accounts": "Bank Accounts",
  };

  return labelMap[last] ?? last.charAt(0).toUpperCase() + last.slice(1);
}

export function TopBar({ pageTitle, userRole, onMenuClick }: TopBarProps) {
  const pathname = usePathname();
  const title = pageTitle ?? deriveTitle(pathname);
  const { data: session } = useSession();

  const userName = session?.user?.name || "User";
  const userInitials = userName
    .split(" ")
    .map((n) => n[0])
    .join("")
    .toUpperCase()
    .slice(0, 2) || "U";

  return (
    <header className="mg-topbar">
      <div className="flex items-center gap-4">
        <button
          onClick={onMenuClick}
          className="lg:hidden p-2 -ml-2 text-white hover:bg-white/10 rounded-lg transition-colors cursor-pointer"
          aria-label="Open menu"
        >
          <Menu className="w-5 h-5" />
        </button>
        <h2 className="text-[16px] font-semibold text-[var(--mg-text-primary)] tracking-tight m-0">
          {title}
        </h2>
      </div>

      <div className="flex items-center gap-4">
        {userRole && (
          <span className={`mg-badge ${userRole === 'admin' ? 'mg-badge-accent' : 'mg-badge-success'}`}>
            {userRole}
          </span>
        )}

        <div className="flex items-center gap-3 pl-3 border-l border-white/10">
          <span className="hidden sm:inline text-xs font-medium text-[var(--mg-text-secondary)]">
            {userName}
          </span>
          <div className="w-9 h-9 rounded-full bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] flex items-center justify-center text-[13px] font-bold text-white shadow-[0_2px_12px_var(--mg-accent-glow)] border-2 border-white/15 cursor-default select-none">
            {userInitials}
          </div>
        </div>
      </div>
    </header>
  );
}
