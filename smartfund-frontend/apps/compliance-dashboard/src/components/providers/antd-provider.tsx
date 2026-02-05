"use client";

import { useTheme } from "@/contexts/theme-context";
import { ConfigProvider, theme as antdTheme } from "antd";
import React from "react";

export function AntdProvider({ children }: { children: React.ReactNode }) {
  const { theme } = useTheme();

  return (
    <ConfigProvider
      theme={{
        algorithm:
          theme === "dark"
            ? antdTheme.darkAlgorithm
            : antdTheme.defaultAlgorithm,
      }}
    >
      {children}
    </ConfigProvider>
  );
}
