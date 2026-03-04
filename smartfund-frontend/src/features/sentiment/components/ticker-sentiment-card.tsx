"use client";

import { TickerSentimentResult } from "@/lib/api/sentiment";

type Props = {
  data: TickerSentimentResult;
};

export function TickerSentimentCard({ data }: Props) {
  const sentimentColors: Record<string, string> = {
    bullish: "text-emerald-600 bg-emerald-50 border-emerald-200",
    bearish: "text-rose-600 bg-rose-50 border-rose-200",
    neutral: "text-slate-600 bg-slate-50 border-slate-200",
  };

  const badgeClass = sentimentColors[data.sentiment] ?? sentimentColors.neutral;

  return (
    <div className="rounded-lg border border-slate-200 bg-white p-4 shadow-sm space-y-3">
      <div className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-medium text-slate-500 uppercase tracking-wide">
            Ticker
          </p>
          <p className="text-xl font-semibold tracking-tight">{data.ticker}</p>
        </div>
        <div
          className={`inline-flex items-center rounded-full border px-3 py-1 text-xs font-semibold ${badgeClass}`}
        >
          <span className="mr-1 uppercase tracking-wide">Sentiment</span>
          <span>{data.sentiment}</span>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-3 text-xs">
        <div className="space-y-1">
          <p className="text-slate-500">Bullish</p>
          <p className="text-sm font-semibold text-emerald-600">
            {(data.bullish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-slate-500">Bearish</p>
          <p className="text-sm font-semibold text-rose-600">
            {(data.bearish_score * 100).toFixed(1)}%
          </p>
        </div>
        <div className="space-y-1">
          <p className="text-slate-500">Neutral</p>
          <p className="text-sm font-semibold text-slate-700">
            {(data.neutral_score * 100).toFixed(1)}%
          </p>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
        <p>
          Articles analyzed:{" "}
          <span className="font-medium text-slate-700">{data.article_count}</span>
        </p>
        <p>
          Provider:{" "}
          <span className="font-medium text-slate-700">{data.provider_used}</span>
        </p>
      </div>
    </div>
  );
}

