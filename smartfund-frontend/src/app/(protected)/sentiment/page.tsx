"use client";

import * as React from "react";

import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { useTickerSentimentHistory } from "@/features/sentiment/queries/use-ticker-sentiment-history";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";
import { TickerSentimentHistoryChart } from "@/features/sentiment/components/ticker-sentiment-history-chart";

export default function SentimentPage() {
  const [ticker, setTicker] = React.useState("AAPL");
  const [input, setInput] = React.useState("AAPL");

  const sentimentQuery = useTickerSentiment({
    ticker,
    lookbackHours: 24,
    limit: 50,
  });

  const historyQuery = useTickerSentimentHistory({
    ticker,
    periodType: "daily",
    days: 30,
  });

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    const next = input.trim().toUpperCase();
    if (next) {
      setTicker(next);
    }
  };

  return (
    <section className="space-y-6">
      <div>
        <h2 className="text-2xl font-semibold">Sentiment</h2>
        <p className="text-sm text-slate-600">
          Explore FinBERT-based sentiment for a ticker and its recent trend.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="flex flex-wrap items-center gap-2">
        <label className="text-xs font-medium text-slate-600" htmlFor="ticker">
          Ticker
        </label>
        <input
          id="ticker"
          type="text"
          value={input}
          onChange={(e) => setInput(e.target.value)}
          className="h-8 rounded-md border border-slate-300 bg-white px-2 text-sm shadow-sm focus:border-slate-500 focus:outline-none focus:ring-1 focus:ring-slate-500"
          placeholder="AAPL"
        />
        <button
          type="submit"
          className="inline-flex h-8 items-center rounded-md bg-slate-900 px-3 text-xs font-medium text-white hover:bg-slate-800"
        >
          Load sentiment
        </button>
      </form>

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1.7fr)]">
        <div className="space-y-3">
          {sentimentQuery.isLoading && (
            <div className="h-32 w-full animate-pulse rounded-lg bg-slate-100" />
          )}
          {sentimentQuery.error && (
            <p className="text-xs text-rose-600">
              Failed to load sentiment for <span className="font-semibold">{ticker}</span>. Please
              try again.
            </p>
          )}
          {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
        </div>

        <div className="space-y-3">
          {historyQuery.isLoading && (
            <div className="h-24 w-full animate-pulse rounded-md bg-slate-100" />
          )}
          {historyQuery.error && (
            <p className="text-xs text-rose-600">
              Failed to load sentiment history for{" "}
              <span className="font-semibold">{ticker}</span>.
            </p>
          )}
          {historyQuery.data && <TickerSentimentHistoryChart data={historyQuery.data} />}
        </div>
      </div>
    </section>
  );
}

