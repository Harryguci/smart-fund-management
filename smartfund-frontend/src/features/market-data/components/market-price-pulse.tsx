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
  const primary = (symbols[0] ?? "AAPL").toUpperCase();
  const quoteQuery = useMarketQuote({ symbol: primary, refetchIntervalMs });
  const historyQuery = useMarketHistory({ symbol: primary, limit: 60 });

  return (
    <div className="space-y-3 rounded-lg border bg-white p-4 shadow-sm">
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
            Market price pulse
          </p>
          <p className="text-xs text-slate-600">
            Near real-time quote snapshot and micro-trend for a key symbol.
          </p>
        </div>
        <div className="text-right">
          <p className="text-xs font-semibold text-slate-900">{primary}</p>
          {quoteQuery.data && (
            <p className="text-[11px] text-slate-500">
              age {formatAgeSeconds(quoteQuery.data.tsUtc)}
            </p>
          )}
        </div>
      </div>

      {quoteQuery.isLoading && (
        <div className="h-16 w-full animate-pulse rounded-md bg-slate-100" />
      )}
      {quoteQuery.error && (
        <p className="text-xs text-rose-600">
          Failed to load quote for <span className="font-semibold">{primary}</span>.
        </p>
      )}
      {quoteQuery.data && (
        <div className="grid grid-cols-2 gap-3 text-sm">
          <div>
            <p className="text-xs text-slate-500">Last</p>
            <p className="text-lg font-semibold text-slate-900">
              {quoteQuery.data.lastPrice.toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 4,
              })}{" "}
              <span className="text-xs font-medium text-slate-500">
                {quoteQuery.data.currency}
              </span>
            </p>
            <p className="text-[11px] text-slate-500">
              as of {new Date(quoteQuery.data.tsUtc).toLocaleTimeString()}
            </p>
          </div>
          <div className="space-y-1 text-right">
            <p className="text-xs text-slate-500">Bid / Ask</p>
            <p className="font-medium text-slate-900">
              {(quoteQuery.data.bid ?? quoteQuery.data.lastPrice).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 4,
              })}{" "}
              /{" "}
              {(quoteQuery.data.ask ?? quoteQuery.data.lastPrice).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 4,
              })}
            </p>
            <p className="text-[11px] text-slate-500">provider {quoteQuery.data.provider}</p>
          </div>
        </div>
      )}

      {historyQuery.data && <PriceHistorySparkline data={historyQuery.data} />}
      {historyQuery.isLoading && (
        <div className="h-20 w-full animate-pulse rounded-md bg-slate-100" />
      )}
      {historyQuery.error && (
        <p className="text-xs text-slate-500">Price history is not available yet.</p>
      )}
    </div>
  );
}

