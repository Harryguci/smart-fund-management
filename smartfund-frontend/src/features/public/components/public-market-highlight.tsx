"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowDown, ArrowUp, Minus, TrendingUp } from "lucide-react";
import { fetchPublicLatestQuotesClient } from "@/lib/api/public-market-data";
import type { MarketQuote } from "@/lib/api/market-data";

const HIGHLIGHT_SYMBOL = "VNINDEX";

type PublicMarketHighlightProps = {
  initialQuote?: MarketQuote | null;
};

export function PublicMarketHighlight({ initialQuote }: PublicMarketHighlightProps) {
  const quoteQuery = useQuery({
    queryKey: ["public", "market", "highlight", HIGHLIGHT_SYMBOL],
    queryFn: async () => {
      const quotes = await fetchPublicLatestQuotesClient([HIGHLIGHT_SYMBOL]);
      return quotes[0] ?? null;
    },
    initialData: initialQuote ?? undefined,
    staleTime: 60_000,
    refetchInterval: 60_000,
  });

  const quote = quoteQuery.data;
  const pct = quote?.changePercent;
  const up = (pct ?? 0) >= 0;
  const flat = pct === undefined || pct === null || pct === 0;
  const TrendIcon = flat ? Minus : up ? ArrowUp : ArrowDown;
  const trendColor = flat
    ? "text-[var(--mg-text-muted)]"
    : up
      ? "text-[var(--mg-success)]"
      : "text-[var(--mg-danger)]";

  return (
    <div className="mg-card flex h-full min-h-[200px] flex-col items-center justify-center gap-2 rounded-2xl border-[var(--mg-border-ghost)] p-5 text-center">
      <div className="flex h-12 w-12 items-center justify-center rounded-full bg-gradient-to-br from-emerald-500/20 to-emerald-600/10">
        <TrendingUp className="h-5 w-5 text-emerald-600" />
      </div>
      <p className="text-[11px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
        {HIGHLIGHT_SYMBOL}
      </p>
      {quoteQuery.isLoading && !quote ? (
        <div className="h-10 w-24 animate-pulse rounded-lg bg-[var(--mg-border-ghost)]/50" />
      ) : quote ? (
        <>
          <p className="text-2xl font-black text-[var(--mg-text-primary)] mg-data">
            {quote.lastPrice.toLocaleString(undefined, {
              minimumFractionDigits: 2,
              maximumFractionDigits: 2,
            })}
          </p>
          <span className={`inline-flex items-center gap-1 text-[11px] font-semibold ${trendColor}`}>
            <TrendIcon className="h-3 w-3" />
            {pct === undefined || pct === null
              ? "—"
              : `${pct >= 0 ? "+" : ""}${pct.toFixed(2)}%`}
          </span>
          <p className="text-[10px] text-[var(--mg-text-muted)]">
            {quote.provider} · cập nhật trực tiếp
          </p>
        </>
      ) : (
        <p className="text-xs text-[var(--mg-text-muted)]">Chưa có báo giá</p>
      )}
    </div>
  );
}
