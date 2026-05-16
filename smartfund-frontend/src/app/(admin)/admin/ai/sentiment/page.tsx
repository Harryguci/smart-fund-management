"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useTickerSentiment } from "@/features/sentiment/queries/use-ticker-sentiment";
import { useTickerSentimentHistory } from "@/features/sentiment/queries/use-ticker-sentiment-history";
import { TickerSentimentCard } from "@/features/sentiment/components/ticker-sentiment-card";
import { TickerSentimentHistoryChart } from "@/features/sentiment/components/ticker-sentiment-history-chart";
import { Zap, TrendingUp } from "lucide-react";

const PRESET_TICKERS = ["AAPL", "IVV", "BTC", "SPY", "GOOGL", "MSFT"];

export default function AdminAiSentimentPage() {
  const t = useTranslations("AdminAiSentiment");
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
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="mg-heading-lg tracking-tight">
          {t("title") || "Market Sentiment"}
        </h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("subtitle") ||
            "Finance-specific AI analysis of news and social data for market tickers. The service can run FinBERT or FinGPT depending on backend configuration."}
        </p>
      </div>

      <div className="mg-card space-y-4">
        <form onSubmit={handleSubmit} className="flex flex-wrap items-end gap-4">
          <div className="flex flex-col gap-1.5 flex-1 min-w-[200px]">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1 flex items-center gap-1.5">
              <Zap className="w-3 h-3" /> {t("tickerLabel") || "Ticker Symbol"}
            </label>
            <div className="flex items-center gap-2">
              <input
                id="ticker"
                type="text"
                value={input}
                onChange={(e) => setInput(e.target.value)}
                className="h-10 w-40 rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all font-bold tracking-wider"
                placeholder="AAPL"
              />
              <button
                type="submit"
                className="mg-btn-primary h-10 px-6 flex items-center justify-center text-xs font-bold"
              >
                {t("analyze") || "Analyze"}
              </button>
            </div>
          </div>

          <div className="flex items-center gap-2 flex-wrap">
            <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest mr-1">
              {t("presets") || "Quick:"}
            </span>
            {PRESET_TICKERS.map((sym) => (
              <button
                key={sym}
                type="button"
                onClick={() => {
                  setTicker(sym);
                  setInput(sym);
                }}
                className={`px-3 py-1.5 rounded-lg text-xs font-bold transition-colors ${
                  ticker === sym
                    ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)] border border-[var(--mg-accent-start)]/30"
                    : "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)] hover:bg-[var(--mg-surface-hover)]"
                }`}
              >
                {sym}
              </button>
            ))}
          </div>
        </form>
      </div>

      <div className="grid gap-6 lg:grid-cols-[400px_minmax(0,1fr)]">
        <div className="mg-card h-fit">
          <div className="flex items-center gap-2 mb-5">
            <div className="w-8 h-8 rounded-lg bg-emerald-500/10 flex items-center justify-center text-emerald-400">
              <TrendingUp className="w-4 h-4" />
            </div>
            <p className="text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">
              {t("currentSnapshot") || "Current Snapshot"}
            </p>
          </div>
          {sentimentQuery.isLoading && (
            <div className="h-48 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
          )}
          {sentimentQuery.error && (
            <p className="text-xs text-rose-400">
              {t("failedSentiment") || "Failed to load sentiment for"}{" "}
              <span className="font-bold">{ticker}</span>.
            </p>
          )}
          {sentimentQuery.data && <TickerSentimentCard data={sentimentQuery.data} />}
        </div>

        <div className="mg-card">
          <div className="flex items-center gap-2 mb-5">
            <div className="w-8 h-8 rounded-lg bg-blue-500/10 flex items-center justify-center text-blue-400">
              <TrendingUp className="w-4 h-4" />
            </div>
            <p className="text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">
              {t("historicalTrend") || "Historical Trend (30d)"}
            </p>
          </div>
          {historyQuery.isLoading && (
            <div className="h-64 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
          )}
          {historyQuery.error && (
            <p className="text-xs text-rose-400">
              {t("failedHistory") || "Historical data unavailable for"}{" "}
              <span className="font-bold">{ticker}</span>.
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
