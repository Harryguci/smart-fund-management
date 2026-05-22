"use client";

import { useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useSession } from "next-auth/react";
import { Bell, Menu, Moon, Plus, Sun } from "lucide-react";
import { Popover } from "antd";
import { useMarkAllNotificationsRead, useMarkNotificationRead, useMyNotifications, useMyUnreadNotificationCount } from "@/features/investor/queries/use-notifications";
import { NotificationPopoverContent } from "@/components/layout/notification-popover-content";
import LanguageSwitcher from "@/components/LanguageSwitcher";
import { useOptionalAdminTopBarTitle } from "@/components/layout/admin-top-bar-title-context";
import { isAdminInvestorDetailPath } from "@/lib/path/admin-investors-path";
import { useTranslations } from "next-intl";

type TopBarProps = {
  pageTitle?: string;
  userRole?: string;
  onMenuClick?: () => void;
  /** When true, shows locale control (requires NextIntlClientProvider above this tree). */
  showLanguageSwitcher?: boolean;
};

/** Derives a human-readable page title from the current URL path */
function deriveTitle(pathname: string, labels: Record<string, string>): string {
  const segments = pathname.split("/").filter(Boolean);
  if (segments.length === 0) return labels.home;

  // Skip role prefix segments
  const skip = ["admin", "(admin)", "(protected)"];
  const meaningful = segments.filter((s) => !skip.includes(s));

  if (meaningful.length === 0) {
    if (segments.includes("admin")) return labels.adminDashboard;
    return labels.dashboard;
  }

  const last = meaningful[meaningful.length - 1];

  const labelMap: Record<string, string> = {
    dashboard: labels.dashboard,
    funds: labels.funds,
    accounting: labels.accounting,
    nav: labels.nav,
    flows: labels.flows,
    risk: labels.risk,
    audit: labels.audit,
    investors: labels.investors,
    profile: labels.profile,
    ekyc: labels.ekyc,
    balances: labels.balances,
    sentiment: labels.sentiment,
    notifications: labels.notifications,
    "bank-accounts": labels.bankAccounts,
    deposit: labels.deposit,
    news: labels.news,
    certificates: labels.certificates,
    reports: labels.reports,
    liabilities: labels.liabilities,
  };

  return labelMap[last] ?? last.charAt(0).toUpperCase() + last.slice(1);
}

/** Resolves title for admin shell only (inside NextIntlClientProvider). */
function AdminTopBarResolvedTitle({
  pageTitle,
  derivedTitle,
  pathname,
}: {
  pageTitle?: string;
  derivedTitle: string;
  pathname: string;
}) {
  const t = useTranslations("Investor");
  const adminTopBar = useOptionalAdminTopBarTitle();
  if (pageTitle) return pageTitle;
  if (adminTopBar?.titleOverride) return adminTopBar.titleOverride;
  if (isAdminInvestorDetailPath(pathname)) return t("topBarInvestorDetail");
  return derivedTitle;
}

export function TopBar({ pageTitle, userRole, onMenuClick, showLanguageSwitcher }: TopBarProps) {
  const pathname = usePathname();
  const router = useRouter();
  const t = useTranslations("TopBar");
  const derivedTitle = deriveTitle(pathname, {
    home: t("route.home"),
    adminDashboard: t("route.adminDashboard"),
    dashboard: t("route.dashboard"),
    funds: t("route.funds"),
    accounting: t("route.accounting"),
    nav: t("route.nav"),
    flows: t("route.flows"),
    risk: t("route.risk"),
    audit: t("route.audit"),
    investors: t("route.investors"),
    profile: t("route.profile"),
    ekyc: t("route.ekyc"),
    balances: t("route.balances"),
    sentiment: t("route.sentiment"),
    notifications: t("route.notifications"),
    bankAccounts: t("route.bankAccounts"),
    deposit: t("route.deposit"),
    news: t("route.news"),
    certificates: t("route.certificates"),
    reports: t("route.reports"),
    liabilities: t("route.liabilities"),
  });
  const { data: session } = useSession();
  const unread = useMyUnreadNotificationCount();
  const notifications = useMyNotifications({ unreadOnly: false, limit: 8, offset: 0 });
  const markAllRead = useMarkAllNotificationsRead();
  const markRead = useMarkNotificationRead();
  const [notificationOpen, setNotificationOpen] = useState(false);
  const [themeMode, setThemeMode] = useState<"light" | "dark">(() => {
    if (typeof document === "undefined") return "dark";
    return document.documentElement.dataset.theme === "light" ? "light" : "dark";
  });

  const userName = session?.user?.name || session?.user.email?.split("@")[0] || "User";
  const userInitials = userName
    .split(" ")
    .map((n) => n[0])
    .join("")
    .toUpperCase()
    .slice(0, 2) || "U";

  const toggleTheme = () => {
    const nextTheme = themeMode === "dark" ? "light" : "dark";
    document.documentElement.dataset.theme = nextTheme;
    localStorage.setItem("sf-theme", nextTheme);
    setThemeMode(nextTheme);
  };

  const unreadCount = unread.data?.unreadCount ?? 0;
  const notificationsHref = pathname.startsWith("/admin") ? "/admin/notifications" : "/notifications";
  const notificationItems = notifications.data?.items ?? [];
  const isAdminFundsPage = pathname.startsWith("/admin/funds");

  const handleNotificationItemClick = async (id: string, isUnread: boolean, to: string | null) => {
    if (isUnread) {
      try {
        await markRead.mutateAsync(id);
      } catch {
        // best effort
      }
    }
    setNotificationOpen(false);
    if (to) {
      router.push(to as never);
    }
  };

  return (
    <header className="mg-topbar">
      <div className="flex items-center gap-4">
        <button
          onClick={onMenuClick}
          className="lg:hidden p-2 -ml-2 text-[var(--mg-text-secondary)] hover:text-[var(--mg-text-primary)] hover:bg-[var(--mg-border-ghost)] rounded-lg transition-colors cursor-pointer"
          aria-label={t("openMenu")}
        >
          <Menu className="w-5 h-5" />
        </button>
        <h2 className="text-[17px] font-semibold text-[var(--mg-text-primary)] tracking-[-0.01em] m-0">
          {showLanguageSwitcher ? (
            <AdminTopBarResolvedTitle
              pageTitle={pageTitle}
              derivedTitle={derivedTitle}
              pathname={pathname}
            />
          ) : (
            pageTitle ?? derivedTitle
          )}
        </h2>
      </div>

      <div className="flex items-center gap-4">
        <button
          type="button"
          className="md:hidden inline-flex relative p-2 rounded-lg text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)] transition-colors cursor-pointer"
          aria-label={t("notifications")}
          onClick={() => router.push(notificationsHref as never)}
          title={unreadCount > 0 ? t("unreadNotifications", { count: unreadCount }) : t("notifications")}
        >
          <Bell size={16} />
          {unreadCount > 0 && (
            <span className="absolute -top-1 -right-1 min-w-4 h-4 px-1 rounded-full bg-[var(--mg-danger)] text-[10px] leading-4 text-[var(--mg-text-inverse)]">
              {unreadCount > 99 ? "99+" : unreadCount}
            </span>
          )}
        </button>

        <Popover
          trigger="click"
          placement="bottomRight"
          content={
            <NotificationPopoverContent
              items={notificationItems}
              unreadCount={unreadCount}
              isMarkingAll={markAllRead.isPending}
              onMarkAllRead={() => markAllRead.mutate()}
              onItemClick={handleNotificationItemClick}
              onViewAll={() => {
                setNotificationOpen(false);
                router.push(notificationsHref as never);
              }}
            />
          }
          open={notificationOpen}
          onOpenChange={setNotificationOpen}
        >
          <button
            type="button"
            className="hidden md:inline-flex relative p-2 rounded-lg text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)] transition-colors cursor-pointer"
            aria-label={t("notifications")}
            title={unreadCount > 0 ? t("unreadNotifications", { count: unreadCount }) : t("notifications")}
          >
            <Bell size={16} />
            {unreadCount > 0 && (
              <span className="absolute -top-1 -right-1 min-w-4 h-4 px-1 rounded-full bg-[var(--mg-danger)] text-[10px] leading-4 text-[var(--mg-text-inverse)]">
                {unreadCount > 99 ? "99+" : unreadCount}
              </span>
            )}
          </button>
        </Popover>
        {showLanguageSwitcher ? (
          <div className="shrink-0 flex items-center">
            <LanguageSwitcher />
          </div>
        ) : null}
        <button
          type="button"
          onClick={toggleTheme}
          className="inline-flex p-2 rounded-lg text-[var(--mg-text-muted)] hover:text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)] transition-colors"
          aria-label={t("switchTheme", { mode: themeMode === "dark" ? t("lightMode") : t("darkMode") })}
          title={t("switchTheme", { mode: themeMode === "dark" ? t("lightMode") : t("darkMode") })}
        >
          {themeMode === "dark" ? <Sun size={16} /> : <Moon size={16} />}
        </button>

        <button
          type="button"
          className="hidden sm:inline-flex items-center gap-2 px-3 py-2 rounded-[10px] bg-[var(--mg-accent-start)] text-[var(--mg-text-inverse)] text-xs font-semibold hover:opacity-95 transition-opacity"
          onClick={() => {
            if (isAdminFundsPage) {
              router.push("/admin/funds?create=1" as never);
            }
          }}
          disabled={!isAdminFundsPage}
        >
          <Plus size={14} />
          {t("newFund")}
        </button>

        {userRole && (
          <span className={`mg-badge ${userRole === 'admin' ? 'mg-badge-accent' : 'mg-badge-success'}`}>
            {userRole}
          </span>
        )}

        <div className="flex items-center gap-3 pl-3 border-l border-[var(--mg-border-ghost)]">
          <span className="hidden sm:inline text-xs font-medium text-[var(--mg-text-secondary)] tracking-[0.01em]">
            {userName}
          </span>
          <div className="w-9 h-9 rounded-full bg-gradient-to-br from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] flex items-center justify-center text-[13px] font-bold text-[var(--mg-text-inverse)] shadow-[0_4px_14px_var(--mg-accent-glow)] border border-[var(--mg-border-strong)] cursor-default select-none">
            {userInitials}
          </div>
        </div>
      </div>
    </header>
  );
}
