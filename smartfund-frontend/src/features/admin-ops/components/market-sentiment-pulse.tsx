"use client";

import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";
import { DEFAULT_SENTIMENT_SYMBOL } from "@/features/sentiment/default-symbols";

type MarketSentimentPulseProps = {
  tickers: string[];
};

export function MarketSentimentPulse({ tickers }: MarketSentimentPulseProps) {
  const primaryTicker = tickers[0] ?? DEFAULT_SENTIMENT_SYMBOL;
  const sentimentQuery = useTickerSentiment({
    ticker: primaryTicker,
    lookbackHours: 24,
    limit: 50,
  });

  return (
    <div className="mg-card space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-1">
            Market sentiment pulse
          </p>
          <p className="text-xs text-[var(--mg-text-secondary)]">
            FinBERT-based sentiment for top fund constituents.
          </p>
        </div>
      </div>
      {sentimentQuery.isLoading && (
        <div className="h-24 w-full animate-pulse rounded-md bg-[var(--mg-bg-subtle)]" />
      )}
      {sentimentQuery.error && (
        <p className="text-xs text-rose-400">
          Failed to load sentiment.
        </p>
      )}
      {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
    </div>
  );
}
