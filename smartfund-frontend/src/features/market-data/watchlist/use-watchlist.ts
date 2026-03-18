"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { loadWatchlist, saveWatchlist } from "./local-storage-watchlist";

export function useWatchlist(initialSymbols: string[] = []) {
  const { data: session } = useSession();
  const userId = (session?.user as { id?: string } | undefined)?.id ?? null;

  const normalizeList = React.useCallback(
    (list: string[]) =>
      list.map((s) => s.trim().toUpperCase()).filter((s) => s.length > 0),
    [],
  );

  const [symbols, setSymbols] = React.useState<string[]>(() => {
    const stored = loadWatchlist(userId);
    if (stored.symbols.length > 0) return stored.symbols;
    return normalizeList(initialSymbols);
  });

  const lastUserIdRef = React.useRef<string | null>(userId);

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

  React.useEffect(() => {
    saveWatchlist(userId, symbols);
  }, [symbols, userId]);

  const addSymbol = React.useCallback((symbol: string) => {
    const normalized = symbol.trim().toUpperCase();
    if (!normalized) return;
    setSymbols((prev) => {
      if (prev.includes(normalized)) return prev;
      return [...prev, normalized];
    });
  }, []);

  const removeSymbol = React.useCallback((symbol: string) => {
    const normalized = symbol.trim().toUpperCase();
    setSymbols((prev) => prev.filter((s) => s !== normalized));
  }, []);

  return {
    symbols,
    addSymbol,
    removeSymbol,
  };
}

