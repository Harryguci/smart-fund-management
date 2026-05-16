"use client";

import * as React from "react";
import { useMarketQuote } from "@/features/market-data/queries/use-market-quote";
import { useMarketHistory } from "@/features/market-data/queries/use-market-history";
import { PriceHistorySparkline } from "@/features/market-data/components/price-history-sparkline";

type MarketPricePulseProps = {
  symbols: string[];
  refetchIntervalMs?: number;
};

function formatAgeSeconds(tsUtc: string) {
  const ts = new Date(tsUtc).getTime();
  const now = Date.now();
  const ageSeconds = Math.max(0, Math.floor((now - ts) / 1000));
  if (ageSeconds < 60) return `${ageSeconds}s`;
  const minutes = Math.floor(ageSeconds / 60);
  return `${minutes}m`;
}

export function MarketPricePulse({ symbols, refetchIntervalMs = 2000 }: MarketPricePulseProps) {
  const primary = (symbols[0] ?? "FPT").toUpperCase();
  const quoteQuery = useMarketQuote({ symbol: primary, refetchIntervalMs });
  const historyQuery = useMarketHistory({ symbol: primary, limit: 60 });

  return (
    <div className="mg-card space-y-4">
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1">
            Market price pulse
          </p>
          <p className="text-xs text-[var(--mg-text-secondary)]">
            Near real-time quote snapshot.
          </p>
        </div>
        <div className="text-right">
          <p className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">{primary}</p>
          {quoteQuery.data && (
            <p className="text-[10px] text-[var(--mg-text-muted)] tracking-wider uppercase font-semibold">
              age {formatAgeSeconds(quoteQuery.data.tsUtc)}
            </p>
          )}
        </div>
      </div>

      {quoteQuery.isLoading && (
        <div className="h-16 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
      )}
      {quoteQuery.error && (
        <p className="text-xs text-rose-400">
          Failed to load quote.
        </p>
      )}
      {quoteQuery.data && (
        <div className="grid grid-cols-2 gap-4">
          <div className="space-y-1">
            <p className="text-[11px] font-medium text-[var(--mg-text-muted)] uppercase tracking-wider leading-none">Last</p>
            <div className="flex items-baseline gap-1.5">
              <span className="mg-heading-lg mg-data leading-none drop-shadow-[0_0_12px_rgba(255,255,255,0.2)]">
                {quoteQuery.data.lastPrice.toLocaleString(undefined, {
                  minimumFractionDigits: 2,
                  maximumFractionDigits: 4,
                })}
              </span>
              <span className="text-[11px] font-bold text-[var(--mg-text-muted)] uppercase">
                {quoteQuery.data.currency}
              </span>
            </div>
          </div>
          <div className="space-y-1 text-right">
            <p className="text-[11px] font-medium text-[var(--mg-text-muted)] uppercase tracking-wider leading-none">Bid / Ask</p>
            <p className="text-sm font-bold text-[var(--mg-text-primary)] mg-data leading-none mt-1.5 opacity-90">
              {(quoteQuery.data.bid ?? quoteQuery.data.lastPrice).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 4,
              })}
              <span className="mx-1.5 text-[var(--mg-text-muted)]">/</span>
              {(quoteQuery.data.ask ?? quoteQuery.data.lastPrice).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 4,
              })}
            </p>
          </div>
        </div>
      )}

      {historyQuery.data && (
        <div className="bg-[var(--mg-bg-subtle)] rounded-2xl p-3 border border-[var(--mg-border-ghost)]">
          <PriceHistorySparkline data={historyQuery.data} />
        </div>
      )}
      {historyQuery.isLoading && (
        <div className="h-20 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
      )}
    </div>
  );
}
