"use client";

import { useSession, signIn } from "next-auth/react";
import { useRouter } from "next/navigation";
import { Button } from "@sfms/ui-components";
import Link from "next/link";
import { Shield, Users, FileText, Settings } from "lucide-react";

export default function Home() {
  const { data: session, status } = useSession();
  const router = useRouter();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-emerald-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-emerald-950/30">
      <main className="flex flex-col items-center justify-center text-center px-4">
        {/* Logo */}
        <div className="mb-8">
          <div className="h-20 w-20 rounded-2xl bg-gradient-to-br from-emerald-600 to-teal-600 flex items-center justify-center shadow-xl">
            <Shield className="h-10 w-10 text-white" />
          </div>
        </div>

        <h1 className="text-4xl font-bold mb-4 bg-gradient-to-r from-emerald-600 to-teal-600 bg-clip-text text-transparent">
          Compliance Dashboard
        </h1>

        {isLoading ? (
          <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
            <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-emerald-600"></div>
            <span>Loading...</span>
          </div>
        ) : isAuthenticated ? (
          <div className="space-y-8">
            <p className="text-xl text-gray-600 dark:text-gray-400">
              Welcome, {session?.user?.name || session?.user?.email}!
            </p>

            {/* Quick Actions */}
            <div className="grid grid-cols-2 gap-4 max-w-md">
              <Link
                href="/compliance"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <Shield className="h-8 w-8 text-emerald-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Compliance
                </span>
              </Link>
              <Link
                href="/users"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <Users className="h-8 w-8 text-emerald-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Users
                </span>
              </Link>
              <Link
                href="/audit"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <FileText className="h-8 w-8 text-emerald-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Audit Logs
                </span>
              </Link>
              <Link
                href="/settings"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <Settings className="h-8 w-8 text-emerald-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Settings
                </span>
              </Link>
            </div>

            <Button
              variant="outline"
              onClick={() => router.push("/auth/signout")}
            >
              Sign Out
            </Button>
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
