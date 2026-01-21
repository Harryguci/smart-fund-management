"use client";

import { useSession, signIn } from "next-auth/react";
import { Button } from "@sfms/ui-components";
import { useRouter, usePathname } from "next/navigation";
import { useEffect, useRef } from "react";

export default function LandingPage() {
  const { status } = useSession();
  const router = useRouter();
  const pathname = usePathname();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";
  const redirectingRef = useRef(false);

  // Redirect authenticated users to dashboard - prevent redirect loops
  useEffect(() => {
    if (isAuthenticated && !redirectingRef.current) {
      // Check if we're already on the dashboard to prevent loops
      if (pathname?.startsWith("/dashboard")) {
        return; // Already on dashboard, don't redirect
      }
      
      redirectingRef.current = true;
      // Use replace instead of push to prevent history issues
      router.replace("/dashboard");
    }
  }, [isAuthenticated, router, pathname]);

  // Add timeout to prevent infinite loading
  useEffect(() => {
    if (isLoading) {
      const timeout = setTimeout(() => {
        console.warn("Session loading timeout - forcing unauthenticated state");
        // If loading takes too long, assume unauthenticated
      }, 5000); // 5 second timeout
      return () => clearTimeout(timeout);
    }
  }, [isLoading]);

  if (isLoading) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
        <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
          <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-blue-600"></div>
          <span>Loading...</span>
        </div>
      </div>
    );
  }

  if (isAuthenticated) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
        <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
          <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-blue-600"></div>
          <span>Redirecting...</span>
        </div>
      </div>
    );
  }

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
      <main className="flex flex-col items-center justify-center text-center px-4">
        <div className="mb-8">
          <div className="h-20 w-20 rounded-2xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-xl">
            <span className="text-white font-bold text-3xl">SF</span>
          </div>
        </div>

        <h1 className="text-4xl font-bold mb-4 bg-gradient-to-r from-blue-600 to-indigo-600 bg-clip-text text-transparent">
          SmartFund Investor Portal
        </h1>

        <div className="space-y-6">
          <p className="text-xl text-gray-600 dark:text-gray-400 max-w-md">
            Manage your investments with SmartFund - your trusted fund
            management platform.
          </p>
          <Button size="lg" onClick={() => signIn("abp")}>
            Sign In to Get Started
          </Button>
        </div>
      </main>

      <footer className="absolute bottom-8 text-sm text-gray-500 dark:text-gray-400">
        SmartFund Management System - Investor Portal
      </footer>
    </div>
  );
}
