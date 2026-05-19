"use client";

import { useState } from "react";
import { SidebarNav } from "@/components/layout/sidebar-nav";
import { TopBar } from "@/components/layout/top-bar";

type AppShellProps = {
  children: React.ReactNode;
};

export function AppShell({ children }: AppShellProps) {
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);

  return (
    <div className="mg-layout">
      <SidebarNav 
        role="investor" 
        isOpen={isSidebarOpen} 
        onClose={() => setIsSidebarOpen(false)} 
      />
      <div className="mg-main">
        <TopBar
          userRole="investor"
          onMenuClick={() => setIsSidebarOpen(true)}
          showLanguageSwitcher
        />
        <main className="mg-content">{children}</main>
      </div>
    </div>
  );
}
