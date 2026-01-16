"use client";

import { useSession, signIn, signOut } from "next-auth/react";
import { Button } from "@sfms/ui-components";
import { useRouter } from "next/navigation";
import { useEffect } from "react";

export default function LandingPage() {
  const { status } = useSession();
  const router = useRouter();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";

  // Handle logout completion after ABP redirect
  useEffect(() => {
    console.log("[HomePage] useEffect - logout check", {
      isAuthenticated,
      status,
      currentUrl: typeof window !== "undefined" ? window.location.href : "N/A",
    });

    // Check if we're returning from ABP logout (using sessionStorage flag)
    const abpLogoutInProgress = typeof window !== "undefined" 
      ? sessionStorage.getItem("abp_logout_in_progress")
      : null;
    
    console.log("[HomePage] sessionStorage abp_logout_in_progress:", abpLogoutInProgress);

    if (abpLogoutInProgress === "true" && isAuthenticated) {
      console.log("[HomePage] Detected ABP logout completion - clearing NextAuth session");
      
      // Clear the flag
      sessionStorage.removeItem("abp_logout_in_progress");
      console.log("[HomePage] Removed sessionStorage flag");
      
      // ABP logout complete, but NextAuth session still exists
      // Clear NextAuth session
      console.log("[HomePage] Calling signOut to clear NextAuth session...");
      signOut({ 
        callbackUrl: "/",
        redirect: false 
      }).then(() => {
        console.log("[HomePage] NextAuth signOut completed - reloading page");
        // Force a page reload to ensure clean state
        window.location.href = "/";
      }).catch((error) => {
        console.error("[HomePage] ERROR during NextAuth signOut:", error);
      });
    }
  }, [isAuthenticated, router, status]);

  // Redirect authenticated users to dashboard
  useEffect(() => {
    // Only redirect if not handling logout
    const abpLogoutInProgress = typeof window !== "undefined" 
      ? sessionStorage.getItem("abp_logout_in_progress")
      : null;
    
    if (isAuthenticated && abpLogoutInProgress !== "true") {
      router.push("/dashboard");
    }
  }, [isAuthenticated, router]);

  if (isLoading || isAuthenticated) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
        <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
          <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-blue-600"></div>
          <span>Loading...</span>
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
