"use client";

import React from "react";
import { useSession } from "next-auth/react";
import { Input, Badge, Avatar, Dropdown } from "antd";
import type { MenuProps } from "antd";
import {
  SearchOutlined,
  BellOutlined,
  UserOutlined,
  MoonOutlined,
  SunOutlined,
} from "@ant-design/icons";
import { useTheme } from "@/contexts/theme-context";

interface HeaderProps {
  collapsed: boolean;
}

export function Header({ collapsed }: HeaderProps) {
  const { data: session } = useSession();
  const { theme: currentTheme, toggleTheme } = useTheme();

  const isDark = currentTheme === "dark";

  const notificationItems: MenuProps["items"] = [
    {
      key: "1",
      label: (
        <div className="py-2">
          <div className="font-medium">New Investment Opportunity</div>
          <div className="text-xs text-gray-500">
            SmartFund Growth Fund is now available
          </div>
        </div>
      ),
    },
    {
      key: "2",
      label: (
        <div className="py-2">
          <div className="font-medium">Portfolio Update</div>
          <div className="text-xs text-gray-500">
            Your quarterly report is ready
          </div>
        </div>
      ),
    },
    { type: "divider" },
    {
      key: "view-all",
      label: "View All Notifications",
    },
  ];

  // Button styles based on theme
  const buttonStyle = isDark
    ? "border-gray-700 bg-gray-800 hover:bg-gray-700 text-gray-300"
    : "border-gray-200 bg-white hover:bg-gray-50 text-gray-600";

  const userInfoStyle = isDark
    ? "border-gray-700 bg-gray-800"
    : "border-gray-200 bg-white";

  return (
    <header
      className={`h-16 px-6 flex items-center justify-between sticky top-0 z-50 transition-[margin-left] duration-200`}
      style={{
        backgroundColor: isDark ? "#0a0a0a" : "#ffffff",
        borderBottom: `1px solid ${isDark ? "#1f2937" : "#e5e7eb"}`,
      }}
    >
      {/* Search Bar */}
      <Input
        placeholder="Search investments, documents..."
        prefix={<SearchOutlined style={{ color: "#9ca3af" }} />}
        className="w-80 me-4 rounded-lg"
        allowClear
      />

      {/* Right Side Actions */}
      <div className="flex items-center gap-3">
        {/* Theme Toggle */}
        <button
          onClick={toggleTheme}
          className={`w-9 h-9 rounded-full flex items-center justify-center cursor-pointer transition-colors border ${buttonStyle}`}
        >
          {isDark ? (
            <SunOutlined style={{ fontSize: 18 }} />
          ) : (
            <MoonOutlined style={{ fontSize: 18 }} />
          )}
        </button>

        {/* Notifications */}
        <Dropdown
          menu={{ items: notificationItems }}
          placement="bottomRight"
          trigger={["click"]}
        >
          <Badge count={2} size="small">
            <div
              className={`w-9 h-9 rounded-full flex items-center justify-center cursor-pointer transition-colors border ${buttonStyle}`}
            >
              <BellOutlined style={{ fontSize: 18 }} />
            </div>
          </Badge>
        </Dropdown>

        {/* User Info */}
        <div
          className={`flex items-center gap-3 py-1.5 px-3 rounded-lg border ${userInfoStyle}`}
        >
          <Avatar
            size={32}
            icon={<UserOutlined />}
            style={{
              background: "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
              flexShrink: 0,
            }}
          />
          <div style={{ lineHeight: 1.3 }}>
            <div
              style={{
                fontWeight: 500,
                fontSize: 14,
                color: isDark ? "#f3f4f6" : "#111827",
              }}
            >
              {session?.user?.name || "Investor"}
            </div>
            <div
              style={{
                fontSize: 12,
                color: isDark ? "#9ca3af" : "#6b7280",
              }}
            >
              Investor
            </div>
          </div>
        </div>
      </div>
    </header>
  );
}
