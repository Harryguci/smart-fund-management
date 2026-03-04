"use client";

import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";

type MarketSentimentPulseProps = {
  tickers: string[];
};

export function MarketSentimentPulse({ tickers }: MarketSentimentPulseProps) {
  const primaryTicker = tickers[0] ?? "AAPL";
  const sentimentQuery = useTickerSentiment({
    ticker: primaryTicker,
    lookbackHours: 24,
    limit: 50,
  });

  return (
    <div className="space-y-3 rounded-lg border bg-white p-4 shadow-sm">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
            Market sentiment pulse
          </p>
          <p className="text-xs text-slate-600">
            Snapshot of FinBERT-based sentiment for a key holding (e.g. top fund constituent).
          </p>
        </div>
      </div>
      {sentimentQuery.isLoading && (
        <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
      )}
      {sentimentQuery.error && (
        <p className="text-xs text-rose-600">
          Failed to load sentiment for <span className="font-semibold">{primaryTicker}</span>.
        </p>
      )}
      {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
    </div>
  );
}

