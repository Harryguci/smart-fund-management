"use client";

import React from "react";
import { usePathname, useRouter } from "next/navigation";
import { useSession, signOut } from "next-auth/react";
import { Layout, Menu, Avatar, Dropdown, Button, theme } from "antd";
import type { MenuProps } from "antd";
import {
  DashboardOutlined,
  UserOutlined,
  WalletOutlined,
  FileTextOutlined,
  SettingOutlined,
  LogoutOutlined,
  MenuFoldOutlined,
  MenuUnfoldOutlined,
  BellOutlined,
  QuestionCircleOutlined,
  PieChartOutlined,
  BankOutlined,
  SafetyOutlined,
} from "@ant-design/icons";

const { Sider } = Layout;

type MenuItem = Required<MenuProps>["items"][number];

function getItem(
  label: React.ReactNode,
  key: React.Key,
  icon?: React.ReactNode,
  children?: MenuItem[]
): MenuItem {
  return {
    key,
    icon,
    children,
    label,
  } as MenuItem;
}

const menuItems: MenuItem[] = [
  getItem("Dashboard", "/dashboard", <DashboardOutlined />),
  getItem("Portfolio", "/portfolio", <PieChartOutlined />, [
    getItem("Overview", "/portfolio"),
    getItem("Holdings", "/portfolio/holdings"),
    getItem("Transactions", "/portfolio/transactions"),
  ]),
  getItem("Investments", "/investments", <WalletOutlined />, [
    getItem("My Funds", "/investments/funds"),
    getItem("Opportunities", "/investments/opportunities"),
    getItem("Performance", "/investments/performance"),
  ]),
  getItem("Documents", "/documents", <FileTextOutlined />, [
    getItem("Reports", "/documents/reports"),
    getItem("Statements", "/documents/statements"),
    getItem("Tax Documents", "/documents/tax"),
  ]),
  getItem("Bank Accounts", "/bank-accounts", <BankOutlined />),
  getItem("KYC & Compliance", "/kyc", <SafetyOutlined />),
  { type: "divider" },
  getItem("Profile", "/profile", <UserOutlined />),
  getItem("Settings", "/settings", <SettingOutlined />),
  getItem("Help & Support", "/help", <QuestionCircleOutlined />),
];

interface SidebarProps {
  collapsed: boolean;
  onCollapse: (collapsed: boolean) => void;
}

export function Sidebar({ collapsed, onCollapse }: SidebarProps) {
  const pathname = usePathname();
  const router = useRouter();
  const { data: session } = useSession();
  const { token } = theme.useToken();

  const handleMenuClick: MenuProps["onClick"] = (e) => {
    router.push(e.key);
  };

  const userMenuItems: MenuProps["items"] = [
    {
      key: "profile",
      icon: <UserOutlined />,
      label: "Profile",
      onClick: () => router.push("/profile"),
    },
    {
      key: "settings",
      icon: <SettingOutlined />,
      label: "Settings",
      onClick: () => router.push("/settings"),
    },
    { type: "divider" },
    {
      key: "logout",
      icon: <LogoutOutlined />,
      label: "Sign Out",
      onClick: () => signOut({ callbackUrl: "/" }),
    },
  ];

  // Find the currently selected key and open keys based on pathname
  const getSelectedKeys = () => {
    // Handle dashboard as default
    if (pathname === "/dashboard" || pathname === "/") {
      return ["/dashboard"];
    }
    return [pathname];
  };

  const getDefaultOpenKeys = () => {
    const openKeys: string[] = [];
    if (pathname.startsWith("/portfolio")) openKeys.push("/portfolio");
    if (pathname.startsWith("/investments")) openKeys.push("/investments");
    if (pathname.startsWith("/documents")) openKeys.push("/documents");
    return openKeys;
  };

  return (
    <Sider
      collapsible
      collapsed={collapsed}
      onCollapse={onCollapse}
      trigger={null}
      width={260}
      collapsedWidth={80}
      style={{
        overflow: "auto",
        height: "100vh",
        position: "fixed",
        left: 0,
        top: 0,
        bottom: 0,
        background: token.colorBgContainer,
        borderRight: `1px solid ${token.colorBorderSecondary}`,
      }}
    >
      {/* Logo Section */}
      <div
        style={{
          height: 64,
          display: "flex",
          alignItems: "center",
          justifyContent: collapsed ? "center" : "flex-start",
          padding: collapsed ? "0" : "0 24px",
          borderBottom: `1px solid ${token.colorBorderSecondary}`,
        }}
      >
        <div
          style={{
            width: 40,
            height: 40,
            borderRadius: 10,
            background: "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            flexShrink: 0,
          }}
        >
          <span style={{ color: "white", fontWeight: "bold", fontSize: 16 }}>
            SF
          </span>
        </div>
        {!collapsed && (
          <span
            style={{
              marginLeft: 12,
              fontWeight: 600,
              fontSize: 18,
              color: token.colorText,
              whiteSpace: "nowrap",
            }}
          >
            SmartFund
          </span>
        )}
      </div>

      {/* Collapse Toggle Button */}
      <div
        style={{
          padding: "12px 16px",
          display: "flex",
          justifyContent: collapsed ? "center" : "flex-end",
        }}
      >
        <Button
          type="text"
          icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
          onClick={() => onCollapse(!collapsed)}
          style={{
            fontSize: 16,
            width: 32,
            height: 32,
          }}
        />
      </div>

      {/* Navigation Menu */}
      <Menu
        mode="inline"
        selectedKeys={getSelectedKeys()}
        defaultOpenKeys={collapsed ? [] : getDefaultOpenKeys()}
        items={menuItems}
        onClick={handleMenuClick}
        style={{
          border: "none",
          background: "transparent",
        }}
      />

      {/* User Profile Section at Bottom */}
      <div
        style={{
          position: "absolute",
          bottom: 0,
          left: 0,
          right: 0,
          padding: collapsed ? "16px 8px" : "16px 24px",
          borderTop: `1px solid ${token.colorBorderSecondary}`,
          background: token.colorBgContainer,
        }}
      >
        <Dropdown
          menu={{ items: userMenuItems }}
          placement="topRight"
          trigger={["click"]}
        >
          <div
            style={{
              display: "flex",
              alignItems: "center",
              cursor: "pointer",
              padding: "8px",
              borderRadius: 8,
              transition: "background 0.2s",
            }}
            onMouseEnter={(e) => {
              e.currentTarget.style.background = token.colorBgTextHover;
            }}
            onMouseLeave={(e) => {
              e.currentTarget.style.background = "transparent";
            }}
          >
            <Avatar
              size={collapsed ? 32 : 40}
              icon={<UserOutlined />}
              style={{
                background: "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
                flexShrink: 0,
              }}
            />
            {!collapsed && (
              <div style={{ marginLeft: 12, overflow: "hidden" }}>
                <div
                  style={{
                    fontWeight: 500,
                    fontSize: 14,
                    color: token.colorText,
                    whiteSpace: "nowrap",
                    overflow: "hidden",
                    textOverflow: "ellipsis",
                  }}
                >
                  {session?.user?.name || "Investor"}
                </div>
                <div
                  style={{
                    fontSize: 12,
                    color: token.colorTextSecondary,
                    whiteSpace: "nowrap",
                    overflow: "hidden",
                    textOverflow: "ellipsis",
                  }}
                >
                  {session?.user?.email || "investor@example.com"}
                </div>
              </div>
            )}
          </div>
        </Dropdown>
      </div>
    </Sider>
  );
}
