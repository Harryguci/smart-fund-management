"use client";

import { useSession, signOut } from "next-auth/react";
import { useEffect, useCallback } from "react";
import { useRouter } from "next/navigation";

/**
 * Logout page that handles OIDC logout flow
 * 1. Redirects to ABP end_session_endpoint to clear ABP session
 * 2. After redirect back, clears NextAuth session
 */
export default function SignOutPage() {
  const { data: session, status } = useSession();
  const router = useRouter();

  const handleNextAuthLogout = useCallback(() => {
    console.log("[SignOut] handleNextAuthLogout called - clearing NextAuth session");
    // Clear NextAuth session and redirect to home
    signOut({ 
      callbackUrl: "/",
      redirect: true 
    });
  }, []);

  const handleAbpLogout = useCallback(async () => {
    console.log("[SignOut] handleAbpLogout called - initiating ABP logout");
    try {
      const authority = process.env.NEXT_PUBLIC_AUTH_AUTHORITY;
      console.log("[SignOut] Authority:", authority);
      
      if (!authority) {
        console.error("[SignOut] ERROR: NEXT_PUBLIC_AUTH_AUTHORITY not configured");
        handleNextAuthLogout();
        return;
      }

      // Use OIDC end_session_endpoint for browser redirect
      // Note: /api/account/logout requires CORS configuration and is meant for server-to-server calls
      // The OIDC end_session_endpoint uses redirects (no CORS issues)
      console.log("[SignOut] Fetching OpenID configuration...");
      const openIdConfigResponse = await fetch(
        `${authority}/.well-known/openid-configuration`
      );

      if (!openIdConfigResponse.ok) {
        console.error("[SignOut] ERROR: Failed to fetch OpenID configuration", openIdConfigResponse.status, openIdConfigResponse.statusText);
        // If we already called /api/account/logout, we can continue
        handleNextAuthLogout();
        return;
      }

      const openIdConfig = await openIdConfigResponse.json();
      console.log("[SignOut] OpenID configuration fetched successfully");
      const endSessionEndpoint = openIdConfig.end_session_endpoint;
      console.log("[SignOut] end_session_endpoint:", endSessionEndpoint);

      if (!endSessionEndpoint) {
        console.warn("[SignOut] WARNING: end_session_endpoint not found");
        // If we already called /api/account/logout, proceed with NextAuth logout
        handleNextAuthLogout();
        return;
      }

      // Get id_token from session for OIDC logout
      const idToken = (session as { idToken?: string })?.idToken;
      console.log("[SignOut] ID Token present:", !!idToken);

      // Build logout URL with post_logout_redirect_uri
      // IMPORTANT: ABP validates post_logout_redirect_uri against configured postLogoutRedirectUris
      const rootUrl = window.location.origin;
      console.log("[SignOut] Root URL (post_logout_redirect_uri):", rootUrl);
      
      const logoutUrl = new URL(endSessionEndpoint);
      
      if (idToken) {
        logoutUrl.searchParams.set("id_token_hint", idToken);
      }
      
      // Use exact root URL as configured in ABP (must match postLogoutRedirectUris exactly)
      logoutUrl.searchParams.set("post_logout_redirect_uri", rootUrl);

      const finalLogoutUrl = logoutUrl.toString();
      console.log("[SignOut] Final logout URL:", finalLogoutUrl.replace(idToken || "", "[ID_TOKEN_REDACTED]"));

      // Store logout flag in sessionStorage before redirect
      // This will persist across the redirect
      sessionStorage.setItem("abp_logout_in_progress", "true");
      console.log("[SignOut] Set sessionStorage flag: abp_logout_in_progress = true");

      // Redirect to ABP logout endpoint (for cookie clearing)
      console.log("[SignOut] Redirecting to ABP end_session_endpoint...");
      window.location.href = finalLogoutUrl;
    } catch (error) {
      console.error("[SignOut] ERROR during ABP logout:", error);
      // Fallback to NextAuth logout if ABP logout fails
      handleNextAuthLogout();
    }
  }, [session, handleNextAuthLogout]);

  useEffect(() => {
    console.log("[SignOut] useEffect triggered", {
      status,
      hasSession: !!session,
      sessionIdToken: !!(session as { idToken?: string })?.idToken,
      currentUrl: typeof window !== "undefined" ? window.location.href : "N/A",
    });

    // Check if we're returning from ABP logout
    // ABP redirects to root URL, so we check sessionStorage flag
    const abpLogoutInProgress = typeof window !== "undefined" 
      ? sessionStorage.getItem("abp_logout_in_progress")
      : null;
    
    console.log("[SignOut] sessionStorage abp_logout_in_progress:", abpLogoutInProgress);

    if (abpLogoutInProgress === "true") {
      console.log("[SignOut] Detected return from ABP logout - clearing NextAuth session");
      // Clear the flag
      sessionStorage.removeItem("abp_logout_in_progress");
      console.log("[SignOut] Removed sessionStorage flag");
      
      // ABP logout complete, now clear NextAuth session
      handleNextAuthLogout();
    } else if (status === "authenticated" && session) {
      console.log("[SignOut] User is authenticated - initiating ABP logout flow");
      // Initial load - redirect to ABP logout endpoint
      handleAbpLogout();
    } else if (status === "unauthenticated") {
      console.log("[SignOut] User is already unauthenticated - redirecting to home");
      // Already logged out, redirect to home
      router.push("/");
    } else {
      console.log("[SignOut] Waiting for session status...", { status });
    }
  }, [status, session, router, handleNextAuthLogout, handleAbpLogout]);

  // Show loading state while processing logout
  return (
    <div className="flex items-center justify-center min-h-screen bg-gray-50 dark:bg-gray-900">
      <div className="text-center">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600 mx-auto"></div>
        <p className="mt-4 text-gray-600 dark:text-gray-400">
          Signing out...
        </p>
      </div>
    </div>
  );
}
