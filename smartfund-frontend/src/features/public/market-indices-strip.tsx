"use client";

import { useQueries, useQuery } from "@tanstack/react-query";
import { ArrowUp, ArrowDown, Minus } from "lucide-react";
import {
  fetchPublicBenchmarksClient,
  fetchPublicLatestQuotesClient,
  fetchPublicQuoteHistoryClient,
} from "@/lib/api/public-market-data";
import type { BenchmarkConfig, MarketQuote } from "@/lib/api/market-data";

function SparklineSvg({
  points,
  positive,
}: {
  points: number[];
  positive: boolean;
}) {
  if (points.length < 2) return null;
  const w = 80;
  const h = 28;
  const min = Math.min(...points);
  const max = Math.max(...points);
  const range = max - min || 1;
  const pts = points.map((v, i) => {
    const x = (i / (points.length - 1)) * w;
    const y = h - ((v - min) / range) * (h - 6) - 3;
    return `${x},${y}`;
  });
  const d = `M${pts[0]} L${pts.slice(1).join(" L")}`;
  const color = positive ? "#0c5216" : "#ba1a1a";
  return (
    <svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} className="shrink-0">
      <path
        d={d}
        fill="none"
        stroke={color}
        strokeWidth={1.5}
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

type MarketIndicesStripProps = {
  initialBenchmarks?: BenchmarkConfig[];
  initialQuotes?: MarketQuote[];
};

export function MarketIndicesStrip({
  initialBenchmarks = [],
  initialQuotes = [],
}: MarketIndicesStripProps) {
  const benchmarksQuery = useQuery({
    queryKey: ["public", "market", "benchmarks"],
    queryFn: fetchPublicBenchmarksClient,
    initialData: initialBenchmarks.length > 0 ? initialBenchmarks : undefined,
    staleTime: 120_000,
  });

  const benchmarks = benchmarksQuery.data ?? [];
  const symbols = benchmarks.map((b) => b.symbol);

  const quotesQuery = useQuery({
    queryKey: ["public", "market", "quotes", symbols.join(",")],
    queryFn: () => fetchPublicLatestQuotesClient(symbols),
    enabled: symbols.length > 0,
    initialData: initialQuotes.length > 0 ? initialQuotes : undefined,
    staleTime: 60_000,
    refetchInterval: 60_000,
  });

  const quotes = quotesQuery.data ?? [];
  const quoteBySymbol = new Map(quotes.map((q) => [q.symbol.toUpperCase(), q]));

  const historyQueries = useQueries({
    queries: benchmarks.map((bench) => ({
      queryKey: ["public", "market", "history", bench.symbol, 32],
      queryFn: () => fetchPublicQuoteHistoryClient(bench.symbol, 32),
      enabled: Boolean(bench.symbol),
      staleTime: 120_000,
    })),
  });

  if (benchmarksQuery.isLoading && benchmarks.length === 0) {
    return (
      <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
        {[1, 2, 3, 4].map((i) => (
          <div
            key={i}
            className="h-24 animate-pulse rounded-2xl bg-[var(--mg-border-ghost)]/50"
          />
        ))}
      </div>
    );
  }

  if (benchmarks.length === 0) {
    return (
      <p className="text-center text-xs text-[var(--mg-text-muted)]">
        Chưa có cấu hình chỉ số thị trường.
      </p>
    );
  }

  const displayBenchmarks = benchmarks.slice(0, 4);

  return (
    <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
      {displayBenchmarks.map((idx, index) => {
        const quote = quoteBySymbol.get(idx.symbol.toUpperCase());
        const history = historyQueries[index]?.data?.points ?? [];
        const sparklinePoints = history.map((p) => p.lastPrice);
        const pct = quote?.changePercent;
        const up = (pct ?? 0) >= 0;
        const Icon = up ? ArrowUp : (pct ?? 0) < 0 ? ArrowDown : Minus;
        const color = up ? "text-[var(--mg-success)]" : "text-[var(--mg-danger)]";

        return (
          <div
            key={idx.key}
            className="mg-card flex flex-col gap-2 rounded-2xl border-[var(--mg-border-ghost)] p-4"
          >
            <div className="flex items-center justify-between gap-2">
              <span className="text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                {idx.displayName}
              </span>
              <span className="font-mono text-[10px] text-[var(--mg-text-muted)]">
                {idx.symbol}
              </span>
            </div>
            <div className="flex items-end justify-between gap-2">
              <div>
                <p className="text-xl font-black tracking-tight text-[var(--mg-text-primary)] mg-data">
                  {quote
                    ? quote.lastPrice.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2,
                      })
                    : "—"}
                </p>
                <span
                  className={`mt-0.5 inline-flex items-center gap-0.5 text-xs font-semibold ${color}`}
                >
                  <Icon size={12} />
                  {pct === undefined || pct === null
                    ? "—"
                    : `${pct >= 0 ? "+" : ""}${pct.toFixed(2)}%`}
                </span>
              </div>
              {sparklinePoints.length >= 2 && (
                <SparklineSvg points={sparklinePoints} positive={up} />
              )}
            </div>
          </div>
        );
      })}
    </div>
  );
}
