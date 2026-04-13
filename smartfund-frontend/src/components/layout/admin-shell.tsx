"use client";

import { useState } from "react";
import { SidebarNav } from "@/components/layout/sidebar-nav";
import { TopBar } from "@/components/layout/top-bar";

type AdminShellProps = {
  children: React.ReactNode;
};

export function AdminShell({ children }: AdminShellProps) {
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);

  return (
    <div className="mg-layout">
      <SidebarNav 
        role="admin" 
        isOpen={isSidebarOpen} 
        onClose={() => setIsSidebarOpen(false)} 
      />
      <div className="mg-main">
        <TopBar 
          userRole="admin" 
          onMenuClick={() => setIsSidebarOpen(true)} 
        />
        <main className="mg-content">
          <div className="space-y-6">{children}</div>
        </main>
      </div>
    </div>
  );
}
