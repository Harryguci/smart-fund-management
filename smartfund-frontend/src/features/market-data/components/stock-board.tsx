"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import { useWatchlist } from "@/features/market-data/watchlist/use-watchlist";
import { upsertMarketSymbol } from "@/lib/api/market-data";

type StockBoardProps = {
  initialSymbols?: string[];
  enableWatchlist?: boolean;
  refetchIntervalMs?: number;
};

const RENDER_TIME = Date.now();

function formatAge(tsUtc?: string | null) {
  if (!tsUtc) return "-";
  const ts = new Date(tsUtc).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

export function StockBoard({
  initialSymbols = [],
  enableWatchlist = true,
  refetchIntervalMs = 5_000,
}: StockBoardProps) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const { symbols, addSymbol, removeSymbol } = useWatchlist(initialSymbols);
  const [inputValue, setInputValue] = React.useState("");
  const [registerError, setRegisterError] = React.useState<string | null>(null);

  const quotesQuery = useMarketQuotesBatch({
    symbols,
    refetchIntervalMs,
  });

  const handleAdd = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!enableWatchlist) return;
    const normalized = inputValue.trim().toUpperCase();
    if (!normalized) return;

    setRegisterError(null);
    addSymbol(normalized);
    setInputValue("");

    if (!accessToken) {
      setRegisterError("Sign in to fetch quotes for new symbols.");
      return;
    }

    try {
      await upsertMarketSymbol({ symbol: normalized, isActive: true }, accessToken);
      await quotesQuery.refetch();
    } catch {
      // The symbol will still be kept in the watchlist; user can try again.
      setRegisterError("Could not register symbol with market data service.");
    }
  };

  const hasSymbols = symbols.length > 0;

  return (
    <div className="mg-card space-y-3">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1">
            Stock board
          </p>
          <p className="text-[11px] text-[var(--mg-text-secondary)]">
            Live quotes watchlist (refreshed every {Math.round(refetchIntervalMs / 1000)}s).
          </p>
        </div>
        {enableWatchlist && (
          <form onSubmit={handleAdd} className="flex items-center gap-1">
            <input
              value={inputValue}
              onChange={(e) => setInputValue(e.target.value)}
              placeholder="Add symbol"
              className="rounded-md border border-[var(--mg-border)] bg-[color-mix(in_srgb,var(--mg-bg)_80%,var(--mg-surface))] px-2 py-1 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
            />
            <button
              type="submit"
              className="mg-btn-secondary px-2 py-1 text-[11px] uppercase tracking-wide"
            >
              Add
            </button>
          </form>
        )}
      </div>

      {quotesQuery.isLoading && hasSymbols && (
        <div className="mt-2 h-24 w-full animate-pulse rounded-xl bg-[color-mix(in_srgb,var(--mg-text-primary)_8%,transparent)]" />
      )}

      {quotesQuery.error && (
        <p className="text-xs text-rose-400">
          Failed to load quotes. Please try again.
        </p>
      )}
      {registerError && (
        <p className="text-xs text-rose-400">
          {registerError}
        </p>
      )}

      {!hasSymbols && (
        <p className="text-xs text-[var(--mg-text-muted)]">
          No symbols in your watchlist yet. {enableWatchlist ? "Add a symbol above to get started." : ""}
        </p>
      )}

      {hasSymbols && (
        <div className="mt-1 overflow-x-auto">
          <table className="min-w-full text-xs">
            <thead>
              <tr className="text-[10px] uppercase tracking-wider text-[var(--mg-text-muted)]">
                <th className="py-1.5 pr-3 text-left font-medium">Symbol</th>
                <th className="py-1.5 px-3 text-right font-medium">Last</th>
                <th className="py-1.5 px-3 text-right font-medium">Bid</th>
                <th className="py-1.5 px-3 text-right font-medium">Ask</th>
                <th className="py-1.5 px-3 text-right font-medium">Currency</th>
                <th className="py-1.5 px-3 text-right font-medium">Provider</th>
                <th className="py-1.5 px-3 text-right font-medium">Override</th>
                <th className="py-1.5 px-3 text-right font-medium">Provider TS</th>
                <th className="py-1.5 pl-3 pr-1 text-right font-medium">Age</th>
                {enableWatchlist && <th className="py-1.5 pl-2 pr-0 text-right font-medium" />}
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border-ghost)]">
              {symbols.map((symbol) => {
                const normalized = symbol.trim().toUpperCase();
                const quote = quotesQuery.data?.find((q) => q.symbol === normalized);

                let ageLabel = "-";
                if (quote) {
                  const ts = new Date(quote.tsUtc).getTime();
                  const ageSeconds = Math.max(0, Math.floor((RENDER_TIME - ts) / 1000));
                  ageLabel = ageSeconds < 60 ? `${ageSeconds}s` : `${Math.floor(ageSeconds / 60)}m`;
                }

                return (
                  <tr key={normalized} className="text-[11px] text-[var(--mg-text-secondary)]">
                    <td className="py-1.5 pr-3 font-semibold text-[var(--mg-text-primary)]">{normalized}</td>
                    <td className="mg-data py-1.5 px-3 text-right font-semibold text-[var(--mg-text-primary)]">
                      {quote
                        ? quote.lastPrice.toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })
                        : "-"}
                    </td>
                    <td className="py-1.5 px-3 text-right">
                      {quote
                        ? (quote.bid ?? quote.lastPrice).toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })
                        : "-"}
                    </td>
                    <td className="py-1.5 px-3 text-right">
                      {quote
                        ? (quote.ask ?? quote.lastPrice).toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })
                        : "-"}
                    </td>
                    <td className="py-1.5 px-3 text-right">{quote ? quote.currency : "-"}</td>
                    <td className="py-1.5 px-3 text-right">{quote ? quote.provider : "-"}</td>
                    <td className="py-1.5 px-3 text-right">
                      {quote ? (quote.isPriceOverridden ? "Yes" : "No") : "-"}
                    </td>
                    <td className="py-1.5 px-3 text-right text-[var(--mg-text-muted)]">
                      {quote?.providerTsUtc ?? quote?.tsUtc ? formatAge(quote.providerTsUtc ?? quote.tsUtc) : "-"}
                    </td>
                    <td className="py-1.5 pl-3 pr-1 text-right text-[var(--mg-text-muted)]">
                      {quote ? ageLabel : "-"}
                    </td>
                    {enableWatchlist && (
                      <td className="py-1.5 pl-2 pr-0 text-right">
                        <button
                          type="button"
                          onClick={() => removeSymbol(normalized)}
                          className="text-[10px] text-[var(--mg-text-muted)] hover:text-rose-400 transition-colors"
                        >
                          Remove
                        </button>
                      </td>
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

