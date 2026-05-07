"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";

export default function AuthCallbackPage() {
  const { status } = useSession();
  const router = useRouter();
  const t = useTranslations("AuthSignIn");

  useEffect(() => {
    if (status === "authenticated") {
      // User is logged in, send them to the dashboard
      router.replace("/dashboard");
    }
  }, [status, router]);

  return (
    <div className="flex h-screen items-center justify-center">
      {t("loading")}
    </div>
  );
}
