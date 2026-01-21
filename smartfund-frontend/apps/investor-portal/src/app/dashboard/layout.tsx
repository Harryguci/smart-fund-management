"use client";

import { useSession } from "next-auth/react";
import { useRouter, usePathname } from "next/navigation";
import { useEffect, useRef } from "react";
import { DashboardLayout } from "@/components/layout";
import { Spin } from "antd";

export default function DashboardLayoutWrapper({
  children,
}: {
  children: React.ReactNode;
}) {
  const { status } = useSession();
  const router = useRouter();
  const pathname = usePathname();
  const redirectingRef = useRef(false);

  useEffect(() => {
    // Only redirect if status is definitively unauthenticated (not loading)
    // and prevent multiple redirects
    if (status === "unauthenticated" && !redirectingRef.current) {
      redirectingRef.current = true;
      // Use replace to prevent back button issues, and include callbackUrl
      router.replace(`/auth/signin?callbackUrl=${encodeURIComponent(pathname)}`);
    }
  }, [status, router, pathname]);

  if (status === "loading") {
    return (
      <div
        style={{
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          minHeight: "100vh",
        }}
      >
        <Spin size="large" />
      </div>
    );
  }

  if (status === "unauthenticated") {
    // Show loading while redirecting
    return (
      <div
        style={{
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          minHeight: "100vh",
        }}
      >
        <Spin size="large" />
      </div>
    );
  }

  return <DashboardLayout>{children}</DashboardLayout>;
}
