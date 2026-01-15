"use client";

import { useSession, signIn, signOut } from "next-auth/react";
import { Button } from "@sfms/ui-components";
import Link from "next/link";

export default function Home() {
  const { data: session, status } = useSession();
  const isLoading = status === "loading";
  const isAuthenticated = status === "authenticated";

  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30">
      <main className="flex flex-col items-center justify-center text-center px-4">
        {/* Logo */}
        <div className="mb-8">
          <div className="h-20 w-20 rounded-2xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-xl">
            <span className="text-white font-bold text-3xl">SF</span>
          </div>
        </div>

        <h1 className="text-4xl font-bold mb-4 bg-gradient-to-r from-blue-600 to-indigo-600 bg-clip-text text-transparent">
          SmartFund Investor Portal
        </h1>

        {isLoading ? (
          <div className="flex items-center gap-2 text-gray-600 dark:text-gray-400">
            <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-blue-600"></div>
            <span>Loading...</span>
          </div>
        ) : isAuthenticated ? (
          <div className="space-y-6">
            <p className="text-xl text-gray-600 dark:text-gray-400">
              Welcome back, {session?.user?.name || session?.user?.email}!
            </p>
            <div className="flex gap-4 justify-center">
              <Link href="/profile">
                <Button>My Profile</Button>
              </Link>
              <Link href="/portfolio">
                <Button variant="outline">Portfolio</Button>
              </Link>
              <Button
                variant="outline"
                onClick={() => signOut({ callbackUrl: "/" })}
              >
                Sign Out
              </Button>
            </div>
          </div>
        ) : (
          <div className="space-y-6">
            <p className="text-xl text-gray-600 dark:text-gray-400 max-w-md">
              Manage your investments with SmartFund - your trusted fund
              management platform.
            </p>
            <Button size="lg" onClick={() => signIn("abp")}>
              Sign In to Get Started
            </Button>
          </div>
        )}
      </main>

      {/* Footer */}
      <footer className="absolute bottom-8 text-sm text-gray-500 dark:text-gray-400">
        SmartFund Management System - Investor Portal
      </footer>
    </div>
  );
}
