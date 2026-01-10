"use client";

import { useSession } from "next-auth/react";
import { useEffect } from "react";
import { httpClient } from "@/lib/http-client";

/**
 * Component to sync NextAuth session with HTTP client
 */
export function AuthSync() {
  const { data: session } = useSession();

  useEffect(() => {
    if (session?.accessToken) {
      httpClient.setToken(session.accessToken);
    } else {
      httpClient.setToken(null);
    }
  }, [session]);

  return null;
}
