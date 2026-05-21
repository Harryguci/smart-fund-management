"use client";

import { useQueries, useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getBenchmarkConfig,
  getLatestQuotes,
  getQuoteHistory,
} from "@/lib/api/market-data";

function Sparkline({ points }: { points: number[] }) {
  if (points.length < 2) return null;
  const min = Math.min(...points);
  const max = Math.max(...points);
  const range = max - min || 1;
  const w = 60;
  const h = 20;
  const xs = points.map((_, i) => (i / (points.length - 1)) * w);
  const ys = points.map((v) => h - ((v - min) / range) * h);
  const d = xs.map((x, i) => `${i === 0 ? "M" : "L"}${x.toFixed(1)},${ys[i].toFixed(1)}`).join(" ");
  const isUp = points[points.length - 1] >= points[0];
  return (
    <svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} className="shrink-0">
      <path
        d={d}
        fill="none"
        stroke={isUp ? "var(--mg-success)" : "var(--mg-danger)"}
        strokeWidth="1.5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export function MarketBenchmarksBar() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const benchmarksQuery = useQuery({
    queryKey: ["market-data", "benchmarks", "bar"],
    queryFn: () => getBenchmarkConfig(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 120_000,
  });

  const benchmarks = (benchmarksQuery.data ?? []).slice(0, 4);
  const symbols = benchmarks.map((b) => b.symbol);

  const quotesQuery = useQuery({
    queryKey: ["market-data", "quotes-batch", "benchmarks-bar", symbols.join(",")],
    queryFn: () => getLatestQuotes(symbols, accessToken!),
    enabled: Boolean(accessToken) && symbols.length > 0,
    staleTime: 60_000,
  });

  const quotes = quotesQuery.data ?? [];
  const quoteBySymbol = new Map(quotes.map((q) => [q.symbol.toUpperCase(), q]));

  const historyQueries = useQueries({
    queries: benchmarks.map((bench) => ({
      queryKey: ["market-data", "history", bench.symbol, 24, "bar"],
      queryFn: () => getQuoteHistory(bench.symbol, accessToken!, { limit: 24 }),
      enabled: Boolean(accessToken),
      staleTime: 120_000,
    })),
  });

  if (!accessToken || benchmarksQuery.isLoading) {
    return (
      <div className="mg-card h-14 animate-pulse rounded-2xl px-4 py-3" />
    );
  }

  if (benchmarks.length === 0) {
    return null;
  }

  return (
    <div className="mg-card px-4 py-3">
      <div className="scrollbar-hide flex items-center gap-6 overflow-x-auto">
        {benchmarks.map((idx, index) => {
          const quote = quoteBySymbol.get(idx.symbol.toUpperCase());
          const history = historyQueries[index]?.data?.points ?? [];
          const sparklinePoints = history.map((p) => p.lastPrice);
          const pct = quote?.changePercent;
          const isUp = (pct ?? 0) >= 0;

          return (
            <div key={idx.key} className="flex shrink-0 items-center gap-3">
              <div className="flex min-w-[80px] flex-col gap-0.5">
                <span className="text-[10px] font-medium uppercase tracking-wider text-[var(--mg-text-muted)]">
                  {idx.displayName}
                </span>
                <span className="text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                  {quote
                    ? quote.lastPrice.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2,
                      })
                    : "—"}
                </span>
              </div>
              <span
                className="shrink-0 text-xs font-semibold mg-data"
                style={{ color: isUp ? "var(--mg-success)" : "var(--mg-danger)" }}
              >
                {pct === undefined || pct === null
                  ? "—"
                  : `${pct >= 0 ? "+" : ""}${pct.toFixed(2)}%`}
              </span>
              {sparklinePoints.length >= 2 && <Sparkline points={sparklinePoints} />}
              <div className="h-6 w-px shrink-0 bg-[var(--mg-border-ghost)] last:hidden" />
            </div>
          );
        })}
      </div>
    </div>
  );
}
