"use client";

import { useSession, signIn } from "next-auth/react";
import { Button } from "@sfms/ui-components";
import { useRouter } from "next/navigation";
import { useEffect } from "react";

export default function LandingPage() {
  const { status } = useSession();
  const router = useRouter();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";

  // Redirect authenticated users to dashboard
  useEffect(() => {
    if (isAuthenticated) {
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
