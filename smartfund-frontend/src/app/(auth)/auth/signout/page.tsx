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

      if (status !== "authenticated" || !session?.idToken) {
        await signOut({ callbackUrl: "/auth/signin", redirect: true });
        return;
      }

      const env = getClientEnv();
      const authority = env.NEXT_PUBLIC_AUTH_AUTHORITY.replace(/\/$/, "");
      
      let endSessionEndpoint: string;
      const oidcHeaders: Record<string, string> = {};
      if (authority.includes("ngrok")) {
        oidcHeaders["ngrok-skip-browser-warning"] = "true";
      }

      try {
        const response = await fetch(`${authority}/.well-known/openid-configuration`, {
          headers: oidcHeaders,
        });
        if (!response.ok) {
          console.error("DEBUG: OIDC config fetch failed with status:", response.status);
          throw new Error("Failed to fetch OIDC config");
        }
        const config = await response.json();
        endSessionEndpoint = config.end_session_endpoint;
      } catch (error) {
        console.error("DEBUG: Failed to fetch end_session_endpoint, falling back to default:", error);
        endSessionEndpoint = `${authority}/connect/endsession`;
      }

      const logoutUrl = new URL(endSessionEndpoint);
      logoutUrl.searchParams.set("id_token_hint", session.idToken);
      logoutUrl.searchParams.set("post_logout_redirect_uri", `${window.location.origin}/auth/signout`);

      sessionStorage.setItem("abp_logout_in_progress", "true");
      window.location.href = logoutUrl.toString();
    };

    void performLogout();
  }, [session?.idToken, status]);

  return <p className="p-8 text-sm text-slate-600">{t("signingOut")}</p>;
}
