"use client";

import { BENCHMARK_INDICES } from "@/features/public/public-mock-data";

function Sparkline({ points }: { points: number[] }) {
  if (points.length < 2) return null;
  const min = Math.min(...points);
  const max = Math.max(...points);
  const range = max - min || 1;
  const w = 60;
  const h = 20;
  const xs = points.map((_, i) => (i / (points.length - 1)) * w);
  const ys = points.map((v) => h - ((v - min) / range) * h);
  const d = xs.map((x, i) => `${i === 0 ? "M" : "L"}${x.toFixed(1)},${ys[i].toFixed(1)}`).join(" ");
  const isUp = points[points.length - 1] >= points[0];
  return (
    <svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} className="shrink-0">
      <path d={d} fill="none" stroke={isUp ? "var(--mg-success)" : "var(--mg-danger)"} strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

export function MarketBenchmarksBar() {
  return (
    <div className="mg-card px-4 py-3">
      <div className="flex items-center gap-6 overflow-x-auto scrollbar-hide">
        {BENCHMARK_INDICES.map((idx) => {
          const isUp = idx.changePercent >= 0;
          return (
            <div key={idx.key} className="flex items-center gap-3 shrink-0">
              <div className="flex flex-col gap-0.5 min-w-[80px]">
                <span className="text-[10px] font-medium uppercase tracking-wider text-[var(--mg-text-muted)]">
                  {idx.displayName}
                </span>
                <span className="text-sm font-bold mg-data text-[var(--mg-text-primary)]">
                  {idx.lastPrice.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                </span>
              </div>
              <span
                className="text-xs font-semibold mg-data shrink-0"
                style={{ color: isUp ? "var(--mg-success)" : "var(--mg-danger)" }}
              >
                {isUp ? "+" : ""}
                {idx.changePercent.toFixed(2)}%
              </span>
              <Sparkline points={idx.sparklinePoints} />
              <div className="w-px h-6 bg-[var(--mg-border-ghost)] shrink-0 last:hidden" />
            </div>
          );
        })}
      </div>
    </div>
  );
}
