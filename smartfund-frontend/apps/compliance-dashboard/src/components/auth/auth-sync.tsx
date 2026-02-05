"use client";

import { useSession } from "next-auth/react";
import { useEffect, useRef } from "react";
import { initializeHttpClient } from "@/lib/http-client";

export function AuthSync() {
  const { data: session } = useSession();
  const initializedRef = useRef(false);

  const sessionRef = useRef(session);

  useEffect(() => {
    sessionRef.current = session;
  }, [session]);

  // const initializedRef = useRef(false); // Removed duplicate

  useEffect(() => {
    if (!initializedRef.current) {
      initializeHttpClient(async () => sessionRef.current?.accessToken ?? null);
      initializedRef.current = true;
    }
  }, []);

  return null;
}
