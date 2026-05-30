"use client";

import { useState } from "react";
import { SidebarNav } from "@/components/layout/sidebar-nav";
import { TopBar } from "@/components/layout/top-bar";
import { InvestorRagFab } from "@/features/investor/components/investor-rag-fab";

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
        <InvestorRagFab />
      </div>
    </div>
  );
}
