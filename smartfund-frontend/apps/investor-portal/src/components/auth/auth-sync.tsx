"use client";

import { getSession, useSession } from "next-auth/react";
import { useEffect, useRef } from "react";
import { initializeHttpClient } from "@/lib/http-client";

/**
 * Component to sync NextAuth session with HTTP client
 * Uses getSession() to always fetch the latest session on each API request
 * 
 * IMPORTANT: This component waits for the session to be available before
 * initializing the HTTP client to prevent race conditions.
 */
export function AuthSync() {
  const initializedRef = useRef(false);
  const { status, data: session } = useSession();

  useEffect(() => {
    // Wait for session to be loaded before initializing HTTP client
    // This prevents race conditions where API calls happen before session is ready
    if (!initializedRef.current && status !== "loading") {
      // Use getSession() to always get the latest session when making API requests
      // This ensures the token is always up-to-date
      initializeHttpClient(async () => {
        try {
          const currentSession = await getSession();
          // Access token is stored in the session object (extended via next-auth.d.ts)
          // The Session type is extended to include accessToken
          const token = currentSession?.accessToken ?? null;
          
          // Debug logging (remove in production)
          if (process.env.NODE_ENV === "development") {
            console.log("[AuthSync] Session retrieved for API request:", {
              hasSession: !!currentSession,
              hasToken: !!token,
              tokenLength: token?.length ?? 0,
              userId: currentSession?.user?.id,
              timestamp: new Date().toISOString(),
            });
          }
          
          if (!token) {
            console.warn("[AuthSync] No access token available in session:", {
              sessionKeys: currentSession ? Object.keys(currentSession) : [],
              hasUser: !!currentSession?.user,
            });
          }
          
          return token;
        } catch (error) {
          console.error("[AuthSync] Error getting session for HTTP client:", error);
          return null;
        }
      });
      initializedRef.current = true;
      
      if (process.env.NODE_ENV === "development") {
        const sessionWithToken = session as { accessToken?: string } | null;
        console.log("[AuthSync] HTTP client initialized", {
          sessionStatus: status,
          hasSession: !!session,
          hasToken: !!sessionWithToken?.accessToken,
        });
      }
    }
  }, [status, session]); // Re-run when session status changes

  return null;
}
