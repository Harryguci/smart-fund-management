"use client";

import { useSession, signIn, signOut } from "next-auth/react";
import { Button } from "@sfms/ui-components";
import Link from "next/link";
import { PieChart, TrendingUp, Wallet, CreditCard } from "lucide-react";

export default function Home() {
  const { data: session, status } = useSession();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-purple-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-purple-950/30">
      <main className="flex flex-col items-center justify-center text-center px-4">
        {/* Logo */}
        <div className="mb-8">
          <div className="h-20 w-20 rounded-2xl bg-gradient-to-br from-purple-600 to-pink-600 flex items-center justify-center shadow-xl">
            <PieChart className="h-10 w-10 text-white" />
          </div>
        </div>

        <h1 className="text-4xl font-bold mb-4 bg-gradient-to-r from-purple-600 to-pink-600 bg-clip-text text-transparent">
          Portfolio Management
        </h1>

        {isLoading ? (
          <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
            <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-purple-600"></div>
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
                href="/balances"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <Wallet className="h-8 w-8 text-purple-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Balances
                </span>
              </Link>
              <Link
                href="/investments"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <TrendingUp className="h-8 w-8 text-purple-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Investments
                </span>
              </Link>
              <Link
                href="/payments"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <CreditCard className="h-8 w-8 text-purple-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  Payments
                </span>
              </Link>
              <Link
                href="/nav"
                className="flex flex-col items-center gap-2 p-6 rounded-xl bg-white dark:bg-gray-800 shadow-lg hover:shadow-xl transition-shadow border border-gray-100 dark:border-gray-700"
              >
                <PieChart className="h-8 w-8 text-purple-600" />
                <span className="font-medium text-gray-900 dark:text-white">
                  NAV
                </span>
              </Link>
            </div>

            <Button
              variant="outline"
              onClick={() => signOut({ callbackUrl: "/" })}
            >
              Sign Out
            </Button>
          </div>
        ) : (
          <div className="space-y-6">
            <p className="text-xl text-gray-600 dark:text-gray-400 max-w-md">
              Portfolio and transaction management for SmartFund Management
              System.
            </p>
            <Button size="lg" onClick={() => signIn("abp")}>
              Sign In to Continue
            </Button>
          </div>
        )}
      </main>

      <footer className="absolute bottom-8 text-sm text-gray-500 dark:text-gray-400">
        SmartFund Management System - Portfolio Management
      </footer>
    </div>
  );
}
