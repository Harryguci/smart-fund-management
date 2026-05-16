"use client";

import * as React from "react";
import { useQueries, useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { useTranslations } from "next-intl";
import { ArrowDown, ArrowUp, Minus } from "lucide-react";
import {
  getBenchmarkConfig,
  getLatestQuotes,
  getQuoteHistory,
  type BenchmarkConfig,
  type MarketQuote,
  type QuoteHistoryPoint,
} from "@/lib/api/market-data";
import { MiniQuoteSparkline } from "@/features/market-intelligence/components/mini-quote-sparkline";

const VIETNAM_BENCHMARK_SYMBOLS = new Set([
  "VNINDEX",
  "VN30",
  "VN30F1M",
  "HNXINDEX",
  "HNX-INDEX",
]);

function isVietnamBenchmark(symbol: string) {
  return VIETNAM_BENCHMARK_SYMBOLS.has(symbol.trim().toUpperCase());
}

function partitionBenchmarks(benchmarks: BenchmarkConfig[]) {
  const vietnam: BenchmarkConfig[] = [];
  const global: BenchmarkConfig[] = [];
  for (const bench of benchmarks) {
    if (isVietnamBenchmark(bench.symbol)) {
      vietnam.push(bench);
    } else {
      global.push(bench);
    }
  }
  return { vietnam, global };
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

type BenchmarkCardProps = {
  bench: BenchmarkConfig;
  quote?: MarketQuote;
  historyPoints: QuoteHistoryPoint[];
};

function BenchmarkCard({ bench, quote, historyPoints }: BenchmarkCardProps) {
  const pct = quote?.changePercent;
  const pctLabel =
    pct === undefined || pct === null
      ? "-"
      : `${pct >= 0 ? "+" : ""}${pct.toFixed(2)}%`;
  const up = (pct ?? 0) >= 0;
  const flat = pct === undefined || pct === null || pct === 0;
  const TrendIcon = flat ? Minus : up ? ArrowUp : ArrowDown;
  const trendColor = flat
    ? "text-[var(--mg-text-muted)]"
    : up
      ? "text-emerald-300"
      : "text-rose-300";

  return (
    <div className="mg-card flex flex-col justify-between gap-2 min-h-[120px]">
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
          className={`inline-flex items-center gap-0.5 text-xs font-bold px-2 py-0.5 rounded-full ${
            up
              ? "bg-emerald-500/15 text-emerald-300"
              : flat
                ? "bg-slate-500/15 text-slate-300"
                : "bg-rose-500/15 text-rose-300"
          }`}
        >
          <TrendIcon size={12} className={trendColor} />
          {pctLabel}
        </span>
      </div>
      <div className="flex items-end justify-between gap-2">
        <span className="text-[10px] text-[var(--mg-text-muted)] font-mono">
          {bench.symbol}
        </span>
        <MiniQuoteSparkline points={historyPoints} />
      </div>
    </div>
  );
}

function BenchmarkSection({
  title,
  benches,
  quoteMap,
  historyBySymbol,
  normalizeSymbol,
  gridClassName,
}: {
  title: string;
  benches: BenchmarkConfig[];
  quoteMap: Map<string, NonNullable<BenchmarkCardProps["quote"]>>;
  historyBySymbol: Map<string, BenchmarkCardProps["historyPoints"]>;
  normalizeSymbol: (value?: string | null) => string;
  gridClassName: string;
}) {
  if (benches.length === 0) return null;

  return (
    <section className="space-y-2">
      <p className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
        {title}
      </p>
      <div className={`grid gap-3 ${gridClassName}`}>
        {benches.map((bench) => {
          const sym = normalizeSymbol(bench.symbol);
          return (
            <BenchmarkCard
              key={bench.key}
              bench={bench}
              quote={quoteMap.get(sym)}
              historyPoints={historyBySymbol.get(sym) ?? []}
            />
          );
        })}
      </div>
    </section>
  );
}

export function BenchmarkStrip() {
  const t = useTranslations("AdminMarket.benchmarkStrip");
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

  const orderedBenchmarks = React.useMemo(() => {
    const list = benchmarksQuery.data ?? [];
    const { vietnam, global } = partitionBenchmarks(list);
    return [...vietnam, ...global];
  }, [benchmarksQuery.data]);

  const { vietnam: vietnamBenchmarks, global: globalBenchmarks } = React.useMemo(
    () => partitionBenchmarks(orderedBenchmarks),
    [orderedBenchmarks],
  );

  const symbols = orderedBenchmarks.map((b) => b.symbol).filter(Boolean);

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
    queries: orderedBenchmarks.map((b) => ({
      queryKey: ["market-data", "history", b.symbol, 40],
      queryFn: () => getQuoteHistory(b.symbol, accessToken!, { limit: 40 }),
      enabled: Boolean(accessToken) && Boolean(b.symbol),
      staleTime: 60_000,
    })),
  });

  const historyBySymbol = React.useMemo(() => {
    const map = new Map<string, BenchmarkCardProps["historyPoints"]>();
    orderedBenchmarks.forEach((bench, index) => {
      map.set(
        normalizeSymbol(bench.symbol),
        historyQueries[index]?.data?.points ?? [],
      );
    });
    return map;
  }, [historyQueries, normalizeSymbol, orderedBenchmarks]);

  if (benchmarksQuery.isLoading) {
    return (
      <div className="space-y-4">
        <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
          {Array.from({ length: 4 }).map((_, i) => (
            <div
              key={`vn-${i}`}
              className="mg-card h-28 animate-pulse bg-[var(--mg-border-ghost)]/45"
            />
          ))}
        </div>
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-3">
          {Array.from({ length: 5 }).map((_, i) => (
            <div
              key={`gl-${i}`}
              className="mg-card h-28 animate-pulse bg-[var(--mg-border-ghost)]/45"
            />
          ))}
        </div>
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
    <div className="space-y-5">
      <BenchmarkSection
        title={t("vietnamSection")}
        benches={vietnamBenchmarks}
        quoteMap={quoteMap}
        historyBySymbol={historyBySymbol}
        normalizeSymbol={normalizeSymbol}
        gridClassName="grid-cols-2 md:grid-cols-4"
      />
      <BenchmarkSection
        title={t("globalSection")}
        benches={globalBenchmarks}
        quoteMap={quoteMap}
        historyBySymbol={historyBySymbol}
        normalizeSymbol={normalizeSymbol}
        gridClassName="grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5"
      />
    </div>
  );
}
