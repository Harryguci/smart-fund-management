"use client";

import { useCurrentUser } from "@/hooks/use-auth";
import { signOut } from "next-auth/react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Button } from "../ui/button";
import {
  LayoutDashboard,
  User,
  Building2,
  Settings,
  LogOut,
  TrendingUp,
  Wallet,
  PieChart,
  FileText,
  Users,
  CreditCard,
  BarChart3,
  Sun,
  Moon,
  ChevronLeft,
  ChevronRight,
} from "lucide-react";
import { useState } from "react";
import { useTheme } from "@/contexts/theme-context";
import { cn } from "@/lib/utils";

/**
 * Vertical sidebar navigation for Fund/Fintech application
 */
export function Sidebar() {
  const { currentUser, isAuthenticated } = useCurrentUser();
  const pathname = usePathname();
  const { theme, toggleTheme } = useTheme();
  const [collapsed, setCollapsed] = useState(false);

  const navigationSections = [
    {
      title: "Overview",
      items: [
        { href: "/", label: "Dashboard", icon: LayoutDashboard },
        { href: "/portfolio", label: "Portfolio", icon: PieChart },
        { href: "/analytics", label: "Analytics", icon: BarChart3 },
      ],
    },
    {
      title: "Fund Management",
      items: [
        { href: "/funds", label: "My Funds", icon: Wallet },
        { href: "/investments", label: "Investments", icon: TrendingUp },
        { href: "/transactions", label: "Transactions", icon: CreditCard },
        { href: "/reports", label: "Reports", icon: FileText },
      ],
    },
    {
      title: "Administration",
      items: [
        { href: "/identity", label: "Identity", icon: User },
        { href: "/tenant-management", label: "Tenants", icon: Building2 },
        { href: "/users", label: "Users", icon: Users },
        { href: "/settings", label: "Settings", icon: Settings },
      ],
    },
  ];

  const isActiveLink = (href: string) => {
    if (href === "/") return pathname === "/";
    return pathname.startsWith(href);
  };

  if (!isAuthenticated) {
    return null;
  }

  return (
    <aside
      className={cn(
        "fixed left-0 top-0 z-40 h-screen transition-all duration-300 border-r shadow-lg",
        "border-gray-200 dark:border-gray-800",
        collapsed ? "w-20" : "w-72"
      )}
      style={{ backgroundColor: "var(--sidebar-bg)" }}
    >
      <div className="flex h-full flex-col">
        {/* Logo Section */}
        <div className="flex h-16 items-center justify-between border-b border-gray-200 dark:border-gray-800 px-4">
          {!collapsed && (
            <Link href="/" className="flex items-center gap-3 group">
              <div className="h-10 w-10 rounded-xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-lg group-hover:shadow-xl transition-shadow">
                <span className="text-white font-bold text-lg">SF</span>
              </div>
              <div className="flex flex-col">
                <span className="text-lg font-bold bg-gradient-to-r from-blue-600 to-indigo-600 bg-clip-text text-transparent">
                  SmartFund
                </span>
                <span className="text-xs text-gray-500 dark:text-gray-400">
                  Fund Management
                </span>
              </div>
            </Link>
          )}
          {collapsed && (
            <Link href="/" className="mx-auto">
              <div className="h-10 w-10 rounded-xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-lg hover:shadow-xl transition-shadow">
                <span className="text-white font-bold text-lg">SF</span>
              </div>
            </Link>
          )}
        </div>

        {/* Navigation */}
        <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-6 scrollbar-thin scrollbar-thumb-gray-300 dark:scrollbar-thumb-gray-700 scrollbar-track-transparent hover:scrollbar-thumb-gray-400 dark:hover:scrollbar-thumb-gray-600">
          {navigationSections.map((section) => (
            <div key={section.title}>
              {!collapsed && (
                <h3 className="px-3 mb-2 text-xs font-semibold text-gray-400 dark:text-gray-500 uppercase tracking-wider">
                  {section.title}
                </h3>
              )}
              <div className="space-y-1">
                {section.items.map((item) => {
                  const Icon = item.icon;
                  const isActive = isActiveLink(item.href);
                  return (
                    <Link
                      key={item.href}
                      href={item.href}
                      className={cn(
                        "flex items-center gap-3 px-3 py-2.5 rounded-lg transition-all group relative",
                        isActive
                          ? "bg-gradient-to-r from-blue-600 to-indigo-600 text-white shadow-md"
                          : "text-gray-700 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-800"
                      )}
                      title={collapsed ? item.label : undefined}
                    >
                      <Icon
                        className={cn(
                          "h-5 w-5 flex-shrink-0",
                          isActive
                            ? "text-white"
                            : "text-gray-500 dark:text-gray-400 group-hover:text-blue-600 dark:group-hover:text-blue-400"
                        )}
                      />
                      {!collapsed && (
                        <span className="font-medium text-sm">
                          {item.label}
                        </span>
                      )}
                      {isActive && !collapsed && (
                        <div className="absolute right-2 w-1.5 h-1.5 rounded-full bg-white" />
                      )}
                    </Link>
                  );
                })}
              </div>
            </div>
          ))}
        </nav>

        {/* Theme Toggle & User Section */}
        <div className="border-t border-gray-200 dark:border-gray-800 p-4 space-y-3">
          {/* User Profile */}
          <div
            className={cn(
              "flex items-center gap-3 p-3 rounded-lg bg-gray-50 dark:bg-gray-800",
              collapsed && "flex-col p-2"
            )}
          >
            <div className="h-10 w-10 rounded-full bg-gradient-to-br from-blue-500 to-indigo-500 flex items-center justify-center flex-shrink-0">
              <span className="text-white text-sm font-semibold">
                {currentUser?.userName?.charAt(0).toUpperCase() || "U"}
              </span>
            </div>
            {!collapsed && (
              <div className="flex-1 min-w-0">
                <p className="text-sm font-medium text-gray-900 dark:text-white truncate">
                  {currentUser?.userName}
                </p>
                <p className="text-xs text-gray-500 dark:text-gray-400 truncate">
                  {currentUser?.email || "Investor"}
                </p>
              </div>
            )}
          </div>

          <div className="flex gap-2">
            <Button
              variant="outline"
              size={collapsed ? "icon" : "sm"}
              onClick={toggleTheme}
              className={cn(
                "transition-colors border-gray-300 dark:border-gray-700 hover:bg-gray-100 dark:hover:bg-gray-800 text-gray-700 dark:text-gray-300",
                collapsed
                  ? "w-max-content"
                  : "w-max-content justify-start gap-3"
              )}
              title={
                collapsed
                  ? theme === "light"
                    ? "Dark Mode"
                    : "Light Mode"
                  : undefined
              }
            >
              {theme === "light" ? (
                <>
                  <Moon className="h-4 w-4" />
                  {/* {!collapsed && <span>Dark Mode</span>} */}
                </>
              ) : (
                <>
                  <Sun className="h-4 w-4" />
                  {/* {!collapsed && <span>Light Mode</span>} */}
                </>
              )}
            </Button>
            {/* Sign Out Button */}
            <Button
              variant="outline"
              size={collapsed ? "icon" : "sm"}
              onClick={() => signOut({ callbackUrl: "/" })}
              className={cn(
                "transition-colors border-red-200 dark:border-red-900 text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-950",
                collapsed ? "w-full" : "w-full justify-start gap-3"
              )}
              title={collapsed ? "Sign Out" : undefined}
            >
              <LogOut className="h-4 w-4" />
              {!collapsed && <span>Sign Out</span>}
            </Button>
          </div>

          {/* Collapse Toggle */}
          <Button
            variant="ghost"
            size="icon"
            onClick={() => setCollapsed(!collapsed)}
            className="w-full hover:bg-gray-100 dark:hover:bg-gray-800"
          >
            {collapsed ? (
              <ChevronRight className="h-4 w-4" />
            ) : (
              <ChevronLeft className="h-4 w-4" />
            )}
          </Button>
        </div>
      </div>
    </aside>
  );
}
