"use client";

import { Sidebar } from "./sidebar";
import { Footer } from "./footer";
import { useCurrentUser } from "@/hooks/use-auth";

interface MainLayoutProps {
  children: React.ReactNode;
}

/**
 * Main application layout with vertical sidebar navigation
 */
export function MainLayout({ children }: MainLayoutProps) {
  const { isAuthenticated } = useCurrentUser();

  return (
    <div className="flex min-h-screen bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30 transition-colors duration-300">
      {isAuthenticated && <Sidebar />}

      <div
        className={`flex flex-col flex-1 ${
          isAuthenticated ? "ml-72" : ""
        } transition-all duration-300`}
      >
        <main className="flex-1 p-6 lg:p-8">
          <div className="relative max-w-7xl mx-auto">
            {/* Decorative Elements */}
            <div className="absolute -top-40 -right-40 w-80 h-80 bg-blue-400/10 dark:bg-blue-600/5 rounded-full blur-3xl pointer-events-none" />
            <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-indigo-400/10 dark:bg-indigo-600/5 rounded-full blur-3xl pointer-events-none" />

            {/* Content */}
            <div className="relative">{children}</div>
          </div>
        </main>
        <Footer />
      </div>
    </div>
  );
}
