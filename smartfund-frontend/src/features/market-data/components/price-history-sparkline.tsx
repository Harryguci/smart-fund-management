"use client";

import * as React from "react";
import type { QuoteHistoryResponse } from "@/lib/api/market-data";

type Props = {
  data: QuoteHistoryResponse;
};

export function PriceHistorySparkline({ data }: Props) {
  const points = data.points.slice().reverse();
  if (!points.length) {
    return <p className="text-xs text-slate-500">No price history available yet.</p>;
  }

  const width = 400;
  const height = 80;
  const padding = 4;

  const prices = points.map((p) => p.lastPrice);
  const min = Math.min(...prices);
  const max = Math.max(...prices);
  const span = max - min || 1;

  const stepX = points.length > 1 ? (width - padding * 2) / (points.length - 1) : 0;

  const pathD = points
    .map((p, index) => {
      const x = padding + stepX * index;
      const normalized = (p.lastPrice - min) / span;
      const y = height - padding - normalized * (height - padding * 2);
      return `${index === 0 ? "M" : "L"} ${x} ${y}`;
    })
    .join(" ");

  const last = points[points.length - 1];
  const first = points[0];
  const change = last.lastPrice - first.lastPrice;
  const changePct = first.lastPrice !== 0 ? (change / first.lastPrice) * 100 : 0;

  return (
    <div className="space-y-2">
      <p className="text-xs font-medium text-slate-600">
        Price trend ({points.length} points){" "}
        <span className={change >= 0 ? "text-emerald-700" : "text-rose-700"}>
          {change >= 0 ? "+" : ""}
          {change.toFixed(2)} ({changePct.toFixed(2)}%)
        </span>
      </p>
      <svg
        viewBox={`0 0 ${width} ${height}`}
        className="w-full max-w-xl rounded-md bg-slate-50 ring-1 ring-slate-200"
        aria-hidden="true"
      >
        <path d={pathD} fill="none" stroke="#0284c7" strokeWidth={2} strokeLinecap="round" />
      </svg>
    </div>
  );
}

