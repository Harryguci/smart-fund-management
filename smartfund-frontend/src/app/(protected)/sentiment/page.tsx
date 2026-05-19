"use client";

import * as React from "react";
import { useTranslations } from "next-intl";

import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { useTickerSentimentHistory } from "@/features/sentiment/queries/use-ticker-sentiment-history";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";
import { TickerSentimentHistoryChart } from "@/features/sentiment/components/ticker-sentiment-history-chart";
import { PageHeader } from "@/components/layout/page-header";
import {
  DEFAULT_SENTIMENT_PRESETS,
  DEFAULT_SENTIMENT_SYMBOL,
} from "@/features/sentiment/default-symbols";

export default function SentimentPage() {
  const t = useTranslations("Sentiment");
  const [ticker, setTicker] = React.useState(DEFAULT_SENTIMENT_SYMBOL);
  const [input, setInput] = React.useState(DEFAULT_SENTIMENT_SYMBOL);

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
    <section className="space-y-8">
      <PageHeader title={t("title")} description={t("subtitle")} />

      <form onSubmit={handleSubmit} className="flex flex-wrap items-center gap-4 bg-[var(--mg-bg-subtle)] p-4 rounded-2xl border border-[var(--mg-border-ghost)]">
        <div className="flex flex-col gap-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1" htmlFor="ticker">
            {t("labelTicker")}
          </label>
          <div className="flex items-center gap-2">
            <input
              id="ticker"
              type="text"
              value={input}
              onChange={(e) => setInput(e.target.value)}
              className="h-10 w-32 rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all font-bold tracking-wider"
              placeholder={DEFAULT_SENTIMENT_SYMBOL}
            />
            <button
              type="submit"
              className="mg-btn-primary h-10 px-6 flex items-center justify-center text-xs"
            >
              {t("analyze")}
            </button>
          </div>
        </div>
      </form>

      <div className="flex flex-wrap items-center gap-2">
        <span className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">{t("presets")}</span>
        {DEFAULT_SENTIMENT_PRESETS.map((symbol) => (
          <button
            key={symbol}
            type="button"
            onClick={() => {
              setTicker(symbol);
              setInput(symbol);
            }}
            className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-colors ${
              ticker === symbol
                ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)] border border-[var(--mg-accent-start)]/30"
                : "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)] hover:bg-[var(--mg-surface-hover)]"
            }`}
          >
            {symbol}
          </button>
        ))}
      </div>

      <div className="grid gap-6 lg:grid-cols-[400px_minmax(0,1fr)]">
        <div className="mg-card h-fit">
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-4">{t("snapshot")}</p>
          {sentimentQuery.isLoading && (
            <div className="h-48 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
          )}
          {sentimentQuery.error && (
            <p className="text-xs text-rose-400">
              {t("failedLoad", { ticker })}
            </p>
          )}
          {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
        </div>

        <div className="mg-card">
          <p className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-4">{t("historicalTrend")}</p>
          {historyQuery.isLoading && (
            <div className="h-64 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
          )}
          {historyQuery.error && (
            <p className="text-xs text-rose-400">
              {t("failedHistory", { ticker })}
            </p>
          )}
          {historyQuery.data && (
            <div className="bg-[var(--mg-bg-subtle)] p-4 rounded-2xl border border-[var(--mg-border-ghost)]">
               <TickerSentimentHistoryChart data={historyQuery.data} />
            </div>
          )}
        </div>
      </div>
    </section>
  );
}
