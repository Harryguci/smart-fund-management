"use client";

import React, { useState } from "react";
import { Layout, ConfigProvider, theme as antTheme } from "antd";
import { Sidebar } from "./sidebar";
import { Header } from "./header";
import { useTheme } from "@/contexts/theme-context";

const { Content } = Layout;

interface DashboardLayoutProps {
  children: React.ReactNode;
}

export function DashboardLayout({ children }: DashboardLayoutProps) {
  const [collapsed, setCollapsed] = useState(false);
  const { theme } = useTheme();

  return (
    <ConfigProvider
      theme={{
        algorithm:
          theme === "dark"
            ? antTheme.darkAlgorithm
            : antTheme.defaultAlgorithm,
        token: {
          colorPrimary: "#2563eb",
          borderRadius: 8,
          fontFamily: "var(--font-geist-sans), system-ui, sans-serif",
        },
        components: {
          Menu: {
            itemBorderRadius: 8,
            subMenuItemBorderRadius: 8,
            itemMarginInline: 12,
            itemMarginBlock: 4,
          },
          Layout: {
            siderBg: theme === "dark" ? "#0a0a0a" : "#ffffff",
            bodyBg: theme === "dark" ? "#0a0a0a" : "#f5f5f5",
            headerBg: theme === "dark" ? "#0a0a0a" : "#ffffff",
          },
        },
      }}
    >
      <Layout style={{ minHeight: "100vh" }}>
        <Sidebar collapsed={collapsed} onCollapse={setCollapsed} />
        <Layout
          style={{
            marginLeft: collapsed ? 80 : 260,
            transition: "margin-left 0.2s",
          }}
        >
          <Header collapsed={collapsed} />
          <Content
            style={{
              margin: 24,
              padding: 24,
              minHeight: 280,
              borderRadius: 12,
              background: theme === "dark" ? "#141414" : "#ffffff",
            }}
          >
            {children}
          </Content>
        </Layout>
      </Layout>
    </ConfigProvider>
  );
}
