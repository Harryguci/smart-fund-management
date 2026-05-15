"use client";

import * as React from "react";
import { useQueries, useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getBenchmarkConfig,
  getLatestQuotes,
  getQuoteHistory,
} from "@/lib/api/market-data";
import { MiniQuoteSparkline } from "@/features/market-intelligence/components/mini-quote-sparkline";

function formatAge(tsUtc?: string | null) {
  if (!tsUtc) return "-";
  const ts = new Date(tsUtc).getTime();
  if (Number.isNaN(ts)) return "-";
  const ageSeconds = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  if (ageSeconds < 3600) return `${Math.floor(ageSeconds / 60)}m`;
  return `${Math.floor(ageSeconds / 3600)}h`;
}

export function BenchmarkStrip() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const normalizeSymbol = React.useCallback(
    (value?: string | null) => value?.trim().toUpperCase() ?? "",
    [],
  );

  const benchmarksQuery = useQuery({
    queryKey: ["market-data", "benchmarks"],
    queryFn: () => getBenchmarkConfig(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 60_000 * 30,
  });

  const symbols = (benchmarksQuery.data ?? [])
    .map((b) => b.symbol)
    .filter(Boolean);

  const quotesQuery = useQuery({
    queryKey: ["market-data", "quotes-batch", "benchmarks", symbols.join(",")],
    queryFn: () => getLatestQuotes(symbols, accessToken!),
    enabled: Boolean(accessToken) && symbols.length > 0,
    refetchInterval: 15_000,
  });

  const quoteMap = React.useMemo(() => {
    const entries = (quotesQuery.data ?? []).map((quote) => [
      normalizeSymbol(quote.symbol),
      quote,
    ] as const);
    return new Map(entries);
  }, [normalizeSymbol, quotesQuery.data]);

  const historyQueries = useQueries({
    queries: (benchmarksQuery.data ?? []).map((b) => ({
      queryKey: ["market-data", "history", b.symbol, 40],
      queryFn: () => getQuoteHistory(b.symbol, accessToken!, { limit: 40 }),
      enabled: Boolean(accessToken) && Boolean(b.symbol),
      staleTime: 60_000,
    })),
  });

  if (benchmarksQuery.isLoading) {
    return (
      <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-3">
        {Array.from({ length: 8 }).map((_, i) => (
          <div
            key={i}
            className="mg-card h-28 animate-pulse bg-[var(--mg-border-ghost)]/45"
          />
        ))}
      </div>
    );
  }

  if (benchmarksQuery.error || !benchmarksQuery.data?.length) {
    return (
      <p className="text-sm text-rose-400">
        Could not load benchmark configuration. Check MarketDataService appsettings Benchmarks.
      </p>
    );
  }

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-3">
      {benchmarksQuery.data.map((bench, index) => {
        const quote = quoteMap.get(normalizeSymbol(bench.symbol));
        const hist = historyQueries[index]?.data?.points ?? [];
        const pct = quote?.changePercent;
        const pctLabel =
          pct === undefined || pct === null
            ? "-"
            : `${pct >= 0 ? "+" : ""}${pct.toFixed(2)}%`;
        const up = (pct ?? 0) >= 0;

        return (
          <div
            key={bench.key}
            className="mg-card flex flex-col justify-between gap-2 min-h-[120px]"
          >
            <div className="flex items-start justify-between gap-2">
              <div>
                <p className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.12em]">
                  {bench.displayName}
                </p>
                <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data tracking-tight mt-0.5">
                  {quote
                    ? quote.lastPrice.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2,
                      })
                    : "-"}
                </p>
                <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                  <div>{quote?.provider ?? "-"}</div>
                  <div>{quote?.tsUtc ? formatAge(quote.tsUtc) : "-"}</div>
                </div>
              </div>
              <span
                className={`text-xs font-bold px-2 py-0.5 rounded-full ${
                  up
                    ? "bg-emerald-500/15 text-emerald-300"
                    : "bg-rose-500/15 text-rose-300"
                }`}
              >
                {pctLabel}
              </span>
            </div>
            <div className="flex items-end justify-between gap-2">
              <span className="text-[10px] text-[var(--mg-text-muted)] font-mono">
                {bench.symbol}
              </span>
              <MiniQuoteSparkline points={hist} />
            </div>
          </div>
        );
      })}
    </div>
  );
}
