"use client";

import { useEffect } from "react";

import { useSession, signIn } from "next-auth/react";
import { useRouter } from "next/navigation";
import { Button } from "@sfms/ui-components";

import { Shield } from "lucide-react";

export default function Home() {
  const { data: session, status } = useSession();
  const router = useRouter();

  useEffect(() => {
    if (status === "authenticated") {
      router.push("/dashboard");
    }
  }, [status, router]);

  const isLoading = status === "loading" || status === "authenticated";
  const isAuthenticated = status === "authenticated";

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-primary/5 dark:from-gray-950 dark:via-gray-900 dark:to-primary/20">
      <main className="flex flex-col items-center justify-center text-center px-4">
        {/* Logo */}
        <div className="mb-8">
          <div className="h-20 w-20 rounded-2xl bg-gradient-to-br from-primary to-teal-600 flex items-center justify-center shadow-xl">
            <Shield className="h-10 w-10 text-primary-foreground" />
          </div>
        </div>

        <h1 className="text-4xl font-bold mb-4 bg-gradient-to-r from-primary to-teal-600 bg-clip-text text-transparent">
          Compliance Dashboard
        </h1>

        {isLoading ? (
          <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
            <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-primary"></div>
            <span>Loading...</span>
          </div>
        ) : (
          <div className="space-y-6">
            <p className="text-xl text-gray-600 dark:text-gray-400 max-w-md">
              Compliance and administration dashboard for SmartFund Management
              System.
            </p>
            <Button size="lg" onClick={() => signIn("abp")}>
              Sign In to Continue
            </Button>
          </div>
        )}
      </main>

      <footer className="absolute bottom-8 text-sm text-gray-500 dark:text-gray-400">
        SmartFund Management System - Compliance Dashboard
      </footer>
    </div>
  );
}
