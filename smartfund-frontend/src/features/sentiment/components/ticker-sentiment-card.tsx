"use client";

import { TickerSentimentResult } from "@/lib/api/sentiment";

type Props = {
  data: TickerSentimentResult;
};

export function TickerSentimentCard({ data }: Props) {
  const provider = data.provider_used?.toLowerCase() ?? "unknown";
  const sentimentStyles: Record<string, { badge: string; text: string; glow: string }> = {
    bullish: {
      badge: "mg-badge-success",
      text: "text-[var(--mg-success)]",
      glow: "drop-shadow-[0_0_8px_rgba(38,229,165,0.4)]",
    },
    bearish: {
      badge: "bg-red-500/10 text-red-400 border border-red-500/20",
      text: "text-red-400",
      glow: "drop-shadow-[0_0_8px_rgba(248,113,113,0.4)]",
    },
    neutral: {
      badge: "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]",
      text: "text-[var(--mg-text-secondary)]",
      glow: "",
    },
  };

  const style = sentimentStyles[data.sentiment] ?? sentimentStyles.neutral;
  const modelLabel =
    provider.includes("fingpt")
      ? "FinGPT"
      : provider.includes("finbert")
        ? "FinBERT"
        : data.provider_used;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest mb-1">
            Ticker
          </p>
          <p className="text-2xl font-black tracking-tighter text-[var(--mg-text-primary)] leading-none break-all">{data.ticker}</p>
        </div>
        <div className={`mg-badge ${style.badge} scale-110`}>
          <span className="mr-1.5 opacity-70">SENTIMENT</span>
          <span className="font-black">{data.sentiment}</span>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-3 bg-[var(--mg-bg-subtle)] p-3 rounded-2xl border border-[var(--mg-border-ghost)]">
        <div className="space-y-1">
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Bullish</p>
          <p className={`text-lg font-bold mg-data leading-none ${sentimentStyles.bullish.text} ${sentimentStyles.bullish.glow}`}>
            {(data.bullish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Bearish</p>
          <p className={`text-lg font-bold mg-data leading-none ${sentimentStyles.bearish.text} ${sentimentStyles.bearish.glow}`}>
            {(data.bearish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Neutral</p>
          <p className={`text-lg font-bold mg-data leading-none ${sentimentStyles.neutral.text}`}>
            {(data.neutral_score * 100).toFixed(1)}%
          </p>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
        <div className="flex items-center gap-1.5">
          <span className="text-[11px] font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">Articles:</span>
          <span className="text-[11px] font-bold text-[var(--mg-text-primary)] mg-data opacity-90">{data.article_count}</span>
        </div>
        <div className="flex items-center gap-1.5">
          <span className="text-[11px] font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">Provider:</span>
          <span className={`text-[11px] font-bold opacity-90 ${
            provider.includes("fingpt")
              ? "text-emerald-300"
              : provider.includes("finbert")
                ? "text-sky-300"
                : "text-[var(--mg-accent-start)]"
          }`}>
            {modelLabel}
          </span>
        </div>
      </div>
    </div>
  );
}
