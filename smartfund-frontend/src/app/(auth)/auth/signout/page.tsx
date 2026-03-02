"use client";

import { useEffect } from "react";
import { signOut, useSession } from "next-auth/react";
import { getClientEnv } from "@/lib/env/client";

export default function SignOutPage() {
  const { data: session, status } = useSession();

  useEffect(() => {
    const performLogout = async () => {
      const searchParams = new URLSearchParams(window.location.search);
      if (searchParams.get("abp") === "done") {
        await signOut({ callbackUrl: "/auth/signin", redirect: true });
        return;
      }

      if (status !== "authenticated" || !session?.idToken) {
        await signOut({ callbackUrl: "/auth/signin", redirect: true });
        return;
      }

      const env = getClientEnv();
      const openIdConfig = (await fetch(
        `${env.NEXT_PUBLIC_AUTH_AUTHORITY}/.well-known/openid-configuration`,
      ).then((response) => response.json())) as { end_session_endpoint: string };

      const logoutUrl = new URL(openIdConfig.end_session_endpoint);
      logoutUrl.searchParams.set("id_token_hint", session.idToken);
      logoutUrl.searchParams.set(
        "post_logout_redirect_uri",
        `${window.location.origin}/auth/signout?abp=done`,
      );

      sessionStorage.setItem("abp_logout_in_progress", "true");
      window.location.href = logoutUrl.toString();
    };

    void performLogout();
  }, [session?.idToken, status]);

  return <p className="p-8 text-sm text-slate-600">Signing you out...</p>;
}
