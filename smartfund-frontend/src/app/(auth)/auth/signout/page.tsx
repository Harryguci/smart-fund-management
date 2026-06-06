"use client";

import { useEffect } from "react";
import { signOut, useSession } from "next-auth/react";
import { getClientEnv } from "@/lib/env/client";
import { useTranslations } from "next-intl";

export default function SignOutPage() {
  const t = useTranslations("AuthSignOut");
  const { data: session, status } = useSession();

  useEffect(() => {
    const performLogout = async () => {
      if (sessionStorage.getItem("abp_logout_in_progress") === "true") {
        sessionStorage.removeItem("abp_logout_in_progress");
        await signOut({ callbackUrl: "/auth/signin", redirect: true });
        return;
      }

      if (status !== "authenticated") {
        await signOut({ callbackUrl: "/auth/signin", redirect: true });
        return;
      }

      const env = getClientEnv();
      const authority = env.NEXT_PUBLIC_AUTH_AUTHORITY.replace(/\/$/, "");
      const endSessionEndpoint = `${authority}/connect/endsession`;

      const logoutUrl = new URL(endSessionEndpoint);
      logoutUrl.searchParams.set("client_id", env.NEXT_PUBLIC_CLIENT_ID);
      logoutUrl.searchParams.set("post_logout_redirect_uri", `${window.location.origin}/auth/signout`);

      sessionStorage.setItem("abp_logout_in_progress", "true");
      window.location.href = logoutUrl.toString();
    };

    void performLogout();
  }, [status]);

  return <p className="p-8 text-sm text-slate-600">{t("signingOut")}</p>;
}
