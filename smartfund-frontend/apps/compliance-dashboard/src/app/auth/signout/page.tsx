"use client";

import { useSession, signOut } from "next-auth/react";
import { useEffect, useCallback, useRef } from "react";
import { useRouter } from "next/navigation";

const OIDC_CACHE_KEY = "oidc_end_session_endpoint";
const LOGOUT_FLAG_KEY = "abp_logout_in_progress";

/**
 * Get cached end_session_endpoint or fetch from OIDC discovery
 */
async function getEndSessionEndpoint(
  authority: string,
): Promise<string | null> {
  // Check cache first
  const cached = sessionStorage.getItem(OIDC_CACHE_KEY);
  if (cached) {
    return cached;
  }

  // Fetch from OIDC discovery
  try {
    const response = await fetch(
      `${authority}/.well-known/openid-configuration`,
    );
    if (!response.ok) return null;

    const config = await response.json();
    const endpoint = config.end_session_endpoint;

    if (endpoint) {
      sessionStorage.setItem(OIDC_CACHE_KEY, endpoint);
    }
    return endpoint || null;
  } catch {
    return null;
  }
}

/**
 * Logout page that handles OIDC logout flow
 * 1. Redirects to ABP end_session_endpoint to clear ABP session
 * 2. After redirect back, clears NextAuth session
 */
export default function SignOutPage() {
  const { data: session, status } = useSession();
  const router = useRouter();
  const isProcessing = useRef(false);

  const handleNextAuthLogout = useCallback(() => {
    signOut({ callbackUrl: "/", redirect: true });
  }, []);

  const handleAbpLogout = useCallback(async () => {
    if (isProcessing.current) return;
    isProcessing.current = true;

    const authority = process.env.NEXT_PUBLIC_AUTH_AUTHORITY;
    if (!authority) {
      handleNextAuthLogout();
      return;
    }

    try {
      const endSessionEndpoint = await getEndSessionEndpoint(authority);
      if (!endSessionEndpoint) {
        handleNextAuthLogout();
        return;
      }

      const idToken = (session as { idToken?: string })?.idToken;
      const logoutUrl = new URL(endSessionEndpoint);

      if (idToken) {
        logoutUrl.searchParams.set("id_token_hint", idToken);
      }

      // Redirect back to this page to complete logout
      logoutUrl.searchParams.set(
        "post_logout_redirect_uri",
        `${window.location.origin}/auth/signout`,
      );

      sessionStorage.setItem(LOGOUT_FLAG_KEY, "true");
      window.location.href = logoutUrl.toString();
    } catch {
      handleNextAuthLogout();
    }
  }, [session, handleNextAuthLogout]);

  useEffect(() => {
    // Check if returning from ABP logout
    const abpLogoutInProgress = sessionStorage.getItem(LOGOUT_FLAG_KEY);

    if (abpLogoutInProgress === "true") {
      sessionStorage.removeItem(LOGOUT_FLAG_KEY);
      handleNextAuthLogout();
      return;
    }

    if (status === "authenticated" && session) {
      handleAbpLogout();
    } else if (status === "unauthenticated") {
      router.push("/");
    }
  }, [status, session, router, handleNextAuthLogout, handleAbpLogout]);

  return (
    <div className="flex items-center justify-center min-h-screen bg-gray-50 dark:bg-gray-900">
      <div className="text-center">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-emerald-600 mx-auto"></div>
        <p className="mt-4 text-gray-600 dark:text-gray-400">Signing out...</p>
      </div>
    </div>
  );
}
