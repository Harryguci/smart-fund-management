"use client";

type WatchlistState = {
  symbols: string[];
};

const STORAGE_KEY_PREFIX = "sfms.watchlist.";

function getStorageKey(userId?: string | null) {
  const suffix = userId && userId.length > 0 ? userId : "anonymous";
  return `${STORAGE_KEY_PREFIX}${suffix}`;
}

export function loadWatchlist(userId?: string | null): WatchlistState {
  if (typeof window === "undefined") {
    return { symbols: [] };
  }

  try {
    const raw = window.localStorage.getItem(getStorageKey(userId));
    if (!raw) return { symbols: [] };
    const parsed = JSON.parse(raw) as WatchlistState;
    if (!Array.isArray(parsed.symbols)) return { symbols: [] };
    return {
      symbols: parsed.symbols
        .map((s) => String(s).trim().toUpperCase())
        .filter((s) => s.length > 0),
    };
  } catch {
    return { symbols: [] };
  }
}

export function saveWatchlist(userId: string | null | undefined, symbols: string[]) {
  if (typeof window === "undefined") {
    return;
  }

  const uniqueSymbols = Array.from(
    new Set(
      symbols
        .map((s) => s.trim().toUpperCase())
        .filter((s) => s.length > 0),
    ),
  );

  const state: WatchlistState = { symbols: uniqueSymbols };

  try {
    window.localStorage.setItem(getStorageKey(userId), JSON.stringify(state));
  } catch {
    // Ignore storage errors (quota, disabled, etc.)
  }
}

