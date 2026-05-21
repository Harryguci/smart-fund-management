"use client";

import type { TickerSentimentResult } from "@/lib/api/sentiment";

const SENTIMENT_VI: Record<string, string> = {
  bullish: "Tích cực",
  bearish: "Tiêu cực",
  neutral: "Trung lập",
};

const SENTIMENT_STYLES: Record<
  string,
  { badge: string; bar: string }
> = {
  bullish: {
    badge: "bg-emerald-500/15 text-emerald-700 border-emerald-500/25",
    bar: "bg-emerald-500",
  },
  bearish: {
    badge: "bg-rose-500/15 text-rose-700 border-rose-500/25",
    bar: "bg-rose-500",
  },
  neutral: {
    badge: "bg-[var(--mg-border-ghost)] text-[var(--mg-text-secondary)] border-[var(--mg-border)]",
    bar: "bg-[var(--mg-text-muted)]",
  },
};

type PublicSentimentTileProps = {
  symbol: string;
  label: string;
  data: TickerSentimentResult;
  selected?: boolean;
  onSelect?: () => void;
};

export function PublicSentimentTile({
  symbol,
  label,
  data,
  selected,
  onSelect,
}: PublicSentimentTileProps) {
  const style = SENTIMENT_STYLES[data.sentiment] ?? SENTIMENT_STYLES.neutral;
  const sentimentLabel = SENTIMENT_VI[data.sentiment] ?? data.sentiment;

  return (
    <button
      type="button"
      onClick={onSelect}
      className={`mg-card w-full rounded-2xl border p-4 text-left transition-all ${
        selected
          ? "border-[var(--mg-accent-start)]/50 ring-2 ring-[var(--mg-accent-start)]/20"
          : "border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)]"
      }`}
    >
      <div className="mb-3 flex items-start justify-between gap-2">
        <div>
          <p className="font-mono text-sm font-black tracking-tight text-[var(--mg-text-primary)]">
            {symbol}
          </p>
          <p className="text-[10px] text-[var(--mg-text-muted)]">{label}</p>
        </div>
        <span
          className={`rounded-full border px-2 py-0.5 text-[10px] font-bold uppercase tracking-wider ${style.badge}`}
        >
          {sentimentLabel}
        </span>
      </div>

      <div className="mb-2 flex h-1.5 overflow-hidden rounded-full bg-[var(--mg-border-ghost)]">
        <div
          className={`${SENTIMENT_STYLES.bullish.bar} opacity-90`}
          style={{ width: `${data.bullish_score * 100}%` }}
        />
        <div
          className={`${SENTIMENT_STYLES.neutral.bar} opacity-70`}
          style={{ width: `${data.neutral_score * 100}%` }}
        />
        <div
          className={`${SENTIMENT_STYLES.bearish.bar} opacity-90`}
          style={{ width: `${data.bearish_score * 100}%` }}
        />
      </div>

      <div className="grid grid-cols-3 gap-1 text-center">
        <div>
          <p className="text-[9px] font-semibold uppercase text-[var(--mg-text-muted)]">
            Tăng
          </p>
          <p className="text-xs font-bold text-emerald-700 mg-data">
            {(data.bullish_score * 100).toFixed(0)}%
          </p>
        </div>
        <div>
          <p className="text-[9px] font-semibold uppercase text-[var(--mg-text-muted)]">
            Trung lập
          </p>
          <p className="text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
            {(data.neutral_score * 100).toFixed(0)}%
          </p>
        </div>
        <div>
          <p className="text-[9px] font-semibold uppercase text-[var(--mg-text-muted)]">
            Giảm
          </p>
          <p className="text-xs font-bold text-rose-700 mg-data">
            {(data.bearish_score * 100).toFixed(0)}%
          </p>
        </div>
      </div>

      <p className="mt-2 text-[10px] text-[var(--mg-text-muted)]">
        {data.article_count} bài viết · độ tin cậy {(data.confidence * 100).toFixed(0)}%
      </p>
    </button>
  );
}
