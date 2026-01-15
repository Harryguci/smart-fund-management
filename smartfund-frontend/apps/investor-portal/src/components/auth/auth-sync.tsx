"use client";

import { useSession } from "next-auth/react";
import { useEffect, useRef } from "react";
import { initializeHttpClient } from "@/lib/http-client";

/**
 * Component to sync NextAuth session with HTTP client
 */
export function AuthSync() {
  const { data: session } = useSession();
  const initializedRef = useRef(false);

  useEffect(() => {
    if (!initializedRef.current) {
      initializeHttpClient(async () => session?.accessToken ?? null);
      initializedRef.current = true;
    }
  }, [session]);

  return null;
}
