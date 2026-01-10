"use client";

import { MainLayout } from "@/components/layout/main-layout";
import { useCurrentUser } from "@/hooks/use-auth";
import { Button } from "@/components/ui/button";
import Link from "next/link";

export default function Home() {
  const { currentUser, isAuthenticated, isLoading } = useCurrentUser();

  return (
    <MainLayout>
      <div className="flex flex-col items-center justify-center min-h-[60vh] text-center">
        <h1 className="text-4xl font-bold mb-4">
          Welcome to SmartFund Management System
        </h1>

        {isLoading ? (
          <p className="text-gray-600">Loading...</p>
        ) : isAuthenticated ? (
          <div className="space-y-4">
            <p className="text-xl text-gray-600">
              Welcome back, {currentUser?.userName}!
            </p>
            <div className="flex gap-4 justify-center mt-8">
              <Link href="/identity">
                <Button>Manage Users</Button>
              </Link>
              <Link href="/tenant-management">
                <Button variant="outline">Manage Tenants</Button>
              </Link>
              <Link href="/settings">
                <Button variant="outline">Settings</Button>
              </Link>
            </div>
          </div>
        ) : (
          <div className="space-y-4">
            <p className="text-xl text-gray-600 mb-8">
              Enterprise fund management system powered by ABP Framework
            </p>
            <Link href="/api/auth/signin">
              <Button size="lg">Sign In to Get Started</Button>
            </Link>
          </div>
        )}
      </div>
    </MainLayout>
  );
}
