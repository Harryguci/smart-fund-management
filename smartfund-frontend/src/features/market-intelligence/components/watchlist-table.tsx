"use client";

import * as React from "react";
import { useQueries } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import Link from "next/link";
import { getQuoteHistory } from "@/lib/api/market-data";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";
import { MiniQuoteSparkline } from "@/features/market-intelligence/components/mini-quote-sparkline";

type Props = {
  symbols: string[];
  onRemoveSymbol?: (symbol: string) => void;
};

function formatCapPlaceholder(symbol: string): string {
  const s = symbol.toUpperCase();
  if (s === "AAPL") return "$2.67T";
  if (s === "IVV" || s === "SPY") return "$412.5B";
  if (s === "BTC" || s === "GBTC") return "$1.34T";
  return "-";
}

function formatAge(tsUtc?: string | null) {
  if (!tsUtc) return "-";
  const ts = new Date(tsUtc).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

export function IntelligenceWatchlistTable({ symbols, onRemoveSymbol }: Props) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const normalizeSymbol = React.useCallback(
    (value?: string | null) => value?.trim().toUpperCase() ?? "",
    [],
  );

  const quotesQuery = useMarketQuotesBatch({
    symbols,
    refetchIntervalMs: 8_000,
  });

  const quoteMap = React.useMemo(() => {
    const entries = (quotesQuery.data ?? []).map((quote) => [
      normalizeSymbol(quote.symbol),
      quote,
    ] as const);
    return new Map(entries);
  }, [normalizeSymbol, quotesQuery.data]);

  const historyQueries = useQueries({
    queries: symbols.map((sym) => ({
      queryKey: ["market-data", "history", sym, 32],
      queryFn: () => getQuoteHistory(sym, accessToken!, { limit: 32 }),
      enabled: Boolean(accessToken) && symbols.length > 0,
      staleTime: 45_000,
    })),
  });

  const hasSymbols = symbols.length > 0;

  return (
    <div className="mg-card p-0 overflow-hidden">
      <div className="bg-[var(--mg-border-ghost)]/40 px-5 py-3 border-b border-[var(--mg-border)] flex items-center justify-between">
        <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
          Market watchlist
        </span>
      </div>
      {!hasSymbols && (
        <p className="px-5 py-8 text-sm text-[var(--mg-text-muted)]">
          Add instruments to populate the watchlist.
        </p>
      )}
      {hasSymbols && (
        <div className="overflow-x-auto">
          <table className="min-w-full text-xs">
            <thead className="bg-[var(--mg-border-ghost)]/25">
              <tr className="text-[10px] uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                <th className="px-5 py-3 text-left font-bold">Asset</th>
                <th className="px-3 py-3 text-right font-bold">Price</th>
                <th className="px-3 py-3 text-right font-bold">Change</th>
                <th className="px-3 py-3 text-right font-bold">Bid / Ask</th>
                <th className="px-3 py-3 text-right font-bold">Mkt cap</th>
                <th className="px-3 py-3 text-right font-bold">Provider</th>
                <th className="px-3 py-3 text-right font-bold">Age</th>
                <th className="px-5 py-3 text-right font-bold">Activity</th>
                {onRemoveSymbol ? (
                  <th className="px-3 py-3 text-right font-bold w-16" />
                ) : null}
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--mg-border)]">
              {symbols.map((symbol, idx) => {
                const normalized = symbol.trim().toUpperCase();
                const quote = quoteMap.get(normalized);
                const hist = historyQueries[idx]?.data?.points ?? [];
                const pct = quote?.changePercent;
                const up = (pct ?? 0) >= 0;
                const spread =
                  quote?.bid != null && quote?.ask != null ? quote.ask - quote.bid : null;

                return (
                  <tr
                    key={normalized}
                    className="text-[11px] text-[var(--mg-text-secondary)] hover:bg-[var(--mg-border-ghost)]/45 transition-colors"
                  >
                    <td className="px-5 py-4">
                      <Link
                        href={`/admin/market/${normalized}`}
                        className="font-black text-[var(--mg-text-primary)] text-sm mg-data hover:text-[var(--mg-accent-start)] transition-colors hover:underline"
                      >
                        {normalized}
                      </Link>
                      <div className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                        {normalized === "AAPL"
                          ? "Equity / Tech"
                          : normalized === "IVV" || normalized === "SPY"
                            ? "ETF / Core"
                            : "Listed"}
                      </div>
                    </td>
                    <td className="px-3 py-4 text-right font-semibold text-[var(--mg-text-primary)] mg-data">
                      {quote
                        ? quote.lastPrice.toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 4,
                          })
                        : "-"}
                    </td>
                    <td className="px-3 py-4 text-right">
                      {pct === undefined || pct === null ? (
                        "-"
                      ) : (
                        <span
                          className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                            up
                              ? "bg-emerald-500/15 text-emerald-300"
                              : "bg-rose-500/15 text-rose-300"
                          }`}
                        >
                          {up ? "+" : ""}
                          {pct.toFixed(2)}%
                        </span>
                      )}
                    </td>
                    <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                      {quote?.bid != null || quote?.ask != null ? (
                        <div className="flex flex-col items-end">
                          <span className="font-mono text-[var(--mg-text-primary)]">
                            {quote?.bid?.toLocaleString(undefined, {
                              minimumFractionDigits: 2,
                              maximumFractionDigits: 4,
                            }) ?? "-"}{" "}
                            /{" "}
                            {quote?.ask?.toLocaleString(undefined, {
                              minimumFractionDigits: 2,
                              maximumFractionDigits: 4,
                            }) ?? "-"}
                          </span>
                          <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                            Spread{" "}
                            {spread != null
                              ? spread.toLocaleString(undefined, {
                                  minimumFractionDigits: 2,
                                  maximumFractionDigits: 4,
                                })
                              : "-"}
                          </span>
                        </div>
                      ) : (
                        "-"
                      )}
                    </td>
                    <td className="px-3 py-4 text-right text-[var(--mg-text-muted)] font-mono">
                      {formatCapPlaceholder(normalized)}
                    </td>
                    <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                      <div className="flex flex-col items-end">
                        <span>{quote?.provider ?? "-"}</span>
                        <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                          {quote?.isPriceOverridden ? "Overridden" : "Live"}
                        </span>
                      </div>
                    </td>
                    <td className="px-3 py-4 text-right text-[var(--mg-text-muted)]">
                      <div className="flex flex-col items-end">
                        <span>{formatAge(quote?.tsUtc)}</span>
                        <span className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                          {quote?.providerTsUtc ?? quote?.tsUtc ? formatAge(quote.providerTsUtc ?? quote.tsUtc) : "-"}
                        </span>
                      </div>
                    </td>
                    <td className="px-5 py-2 text-right">
                      <MiniQuoteSparkline points={hist} className="ml-auto" />
                    </td>
                    {onRemoveSymbol ? (
                      <td className="px-3 py-4 text-right">
                        <button
                          type="button"
                          onClick={() => onRemoveSymbol(normalized)}
                          className="text-[10px] text-[var(--mg-text-muted)] hover:text-rose-400 transition-colors"
                        >
                          Remove
                        </button>
                      </td>
                    ) : null}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
      {quotesQuery.error && (
        <p className="px-5 py-3 text-xs text-rose-400">
          Failed to refresh watchlist quotes.
        </p>
      )}
    </div>
  );
}
