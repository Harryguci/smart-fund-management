"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { loadWatchlist, saveWatchlist } from "./local-storage-watchlist";
import { useDashboardPreferences } from "@/lib/api/dashboard-preferences";

export function useWatchlist(initialSymbols: string[] = []) {
  const { data: session } = useSession();
  const userId = (session?.user as { id?: string } | undefined)?.id ?? null;
  
  // Fetch server-side preferences
  const { data: preferences, isLoading: prefsLoading, mutate: mutatePrefs } = useDashboardPreferences(
    userId ? { enabled: true } : { enabled: false }
  );

  const normalizeList = React.useCallback(
    (list: string[]) =>
      list.map((s) => s.trim().toUpperCase()).filter((s) => s.length > 0),
    [],
  );

  // Determine initial symbols: server preferences -> local storage -> initial props
  const [symbols, setSymbols] = React.useState<string[]>(() => {
    // First, try to get from server preferences (if already loaded)
    if (preferences?.watchlistSymbols) {
      try {
        const serverSymbols = JSON.parse(preferences.watchlistSymbols) as string[];
        if (serverSymbols.length > 0) {
          return normalizeList(serverSymbols);
        }
      } catch (e) {
        console.error("Failed to parse server watchlist symbols", e);
      }
    }
    
    // Fallback to local storage
    const stored = loadWatchlist(userId);
    if (stored.symbols.length > 0) return stored.symbols;
    
    // Last resort: initial props
    return normalizeList(initialSymbols);
  });

  const lastUserIdRef = React.useRef<string | null>(userId);

  // Sync with server preferences when they load
  React.useEffect(() => {
    if (preferences?.watchlistSymbols && !prefsLoading) {
      try {
        const serverSymbols = JSON.parse(preferences.watchlistSymbols) as string[];
        const normalized = normalizeList(serverSymbols);
        if (JSON.stringify(normalized) !== JSON.stringify(symbols)) {
          setSymbols(normalized);
          // Also update local storage for offline fallback
          saveWatchlist(userId, normalized);
        }
      } catch (e) {
        console.error("Failed to parse server watchlist symbols", e);
      }
    }
  }, [preferences, prefsLoading, symbols, userId, normalizeList]);

  React.useEffect(() => {
    // When the session/userId becomes available (or changes), rehydrate from the correct key.
    // Also migrate symbols from the previous key (often "anonymous") if the new key is empty.
    const previousUserId = lastUserIdRef.current;
    if (previousUserId === userId) return;

    const nextStored = loadWatchlist(userId);
    if (nextStored.symbols.length > 0) {
      setSymbols(nextStored.symbols);
    } else {
      const prevStored = loadWatchlist(previousUserId);
      const merged = Array.from(
        new Set([...prevStored.symbols, ...symbols].map((s) => s.trim().toUpperCase())),
      ).filter((s) => s.length > 0);

      if (merged.length > 0) {
        setSymbols(merged);
        saveWatchlist(userId, merged);
      }
    }

    lastUserIdRef.current = userId;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [userId]);

  // Save to local storage whenever symbols change
  React.useEffect(() => {
    saveWatchlist(userId, symbols);
  }, [symbols, userId]);

  const addSymbol = React.useCallback(async (symbol: string) => {
    const normalized = symbol.trim().toUpperCase();
    if (!normalized) return;
    
    setSymbols((prev) => {
      if (prev.includes(normalized)) return prev;
      return [...prev, normalized];
    });
    
    // TODO: Update server preferences via API
    // This would be implemented when we have the update API
  }, []);

  const removeSymbol = React.useCallback(async (symbol: string) => {
    const normalized = symbol.trim().toUpperCase();
    setSymbols((prev) => prev.filter((s) => s !== normalized));
    
    // TODO: Update server preferences via API
  }, []);

  return {
    symbols,
    addSymbol,
    removeSymbol,
    isLoading: prefsLoading,
  };
}

