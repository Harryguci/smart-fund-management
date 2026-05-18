"use client";

import Link from "next/link";
import type { Route } from "next";
import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";
import { DEFAULT_SENTIMENT_SYMBOL } from "@/features/sentiment/default-symbols";

const PRIMARY_TICKER = DEFAULT_SENTIMENT_SYMBOL;

export function SentimentRail() {
  const sentimentQuery = useTickerSentiment({
    ticker: PRIMARY_TICKER,
    lookbackHours: 24,
    limit: 50,
  });

  return (
    <div className="mg-card space-y-4 min-h-[320px]">
      <div className="flex items-center justify-between gap-2">
        <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.15em]">
          Live sentiment
        </p>
        <span className="text-[10px] text-[var(--mg-text-secondary)]">{PRIMARY_TICKER}</span>
      </div>
      {sentimentQuery.isLoading && <div className="h-40 w-full animate-pulse rounded-md bg-[var(--mg-border-ghost)]/50" />}
      {sentimentQuery.error && (
        <p className="text-xs text-rose-400">Sentiment service unavailable. Try again later.</p>
      )}
      {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
      <div className="pt-2 border-t border-[var(--mg-border)]">
        <Link
          href={"/admin/ai/sentiment" as Route}
          className="text-xs font-semibold text-[var(--mg-accent-start)] hover:underline"
        >
          View all intelligence reports
        </Link>
      </div>
    </div>
  );
}
