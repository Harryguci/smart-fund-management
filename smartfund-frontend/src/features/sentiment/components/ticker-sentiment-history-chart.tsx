"use client";

import { TickerAggregateHistoryResponse } from "@/lib/api/sentiment";

type Props = {
  data: TickerAggregateHistoryResponse;
};

export function TickerSentimentHistoryChart({ data }: Props) {
  const points = data.points;
  if (!points.length) {
    return (
      <p className="text-xs text-slate-500">
        No historical data available for this ticker and period yet.
      </p>
    );
  }

  // Simple sparkline over confidence score for now
  const width = 400;
  const height = 80;
  const padding = 4;

  const confidences = points.map((p) => p.confidence);
  const min = Math.min(...confidences);
  const max = Math.max(...confidences);
  const span = max - min || 1;

  const stepX = points.length > 1 ? (width - padding * 2) / (points.length - 1) : 0;

  const pathD = points
    .map((p, index) => {
      const x = padding + stepX * index;
      const normalized = (p.confidence - min) / span;
      const y = height - padding - normalized * (height - padding * 2);
      return `${index === 0 ? "M" : "L"} ${x} ${y}`;
    })
    .join(" ");

  return (
    <div className="space-y-2">
      <p className="text-xs font-medium text-slate-600">
        Confidence trend ({data.period_type}, {points.length} points)
      </p>
      <svg
        viewBox={`0 0 ${width} ${height}`}
        className="w-full max-w-xl rounded-md bg-slate-50 ring-1 ring-slate-200"
        aria-hidden="true"
      >
        <path d={pathD} fill="none" stroke="#0f766e" strokeWidth={2} strokeLinecap="round" />
      </svg>
      <p className="text-[11px] text-slate-500">
        Showing model confidence over time; higher values indicate stronger dominant sentiment.
      </p>
    </div>
  );
}

