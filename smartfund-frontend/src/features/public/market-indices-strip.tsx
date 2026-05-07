"use client";

import { ArrowUp, ArrowDown, Minus } from "lucide-react";
import { BENCHMARK_INDICES } from "@/features/public/public-mock-data";

function SparklineSvg({
  points,
  positive,
}: {
  points: number[];
  positive: boolean;
}) {
  if (points.length < 2) return null;
  const w = 80;
  const h = 28;
  const min = Math.min(...points);
  const max = Math.max(...points);
  const range = max - min || 1;
  const pts = points.map((v, i) => {
    const x = (i / (points.length - 1)) * w;
    const y = h - ((v - min) / range) * (h - 6) - 3;
    return `${x},${y}`;
  });
  const d = `M${pts[0]} L${pts.slice(1).join(" L")}`;
  const color = positive ? "#96dea1" : "#ff8b88";
  return (
    <svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} className="shrink-0">
      <path
        d={d}
        fill="none"
        stroke={color}
        strokeWidth={1.5}
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export function MarketIndicesStrip() {
  return (
    <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
      {BENCHMARK_INDICES.map((idx) => {
        const up = idx.changePercent >= 0;
        const Icon = up ? ArrowUp : idx.changePercent < 0 ? ArrowDown : Minus;
        const color = up
          ? "text-[var(--mg-success)]"
          : "text-[var(--mg-danger)]";
        return (
          <div
            key={idx.key}
            className="mg-card flex flex-col gap-2 p-4 rounded-2xl border-[var(--mg-border-ghost)]"
          >
            <div className="flex items-center justify-between gap-2">
              <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-[0.12em]">
                {idx.displayName}
              </span>
              <span className="text-[10px] text-[var(--mg-text-muted)] font-mono">
                {idx.symbol}
              </span>
            </div>
            <div className="flex items-end justify-between gap-2">
              <div>
                <p className="text-xl font-black text-[var(--mg-text-primary)] mg-data tracking-tight">
                  {idx.lastPrice.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2,
                  })}
                </p>
                <span
                  className={`inline-flex items-center gap-0.5 text-xs font-semibold ${color} mt-0.5`}
                >
                  <Icon size={12} />
                  {idx.changePercent >= 0 ? "+" : ""}
                  {idx.changePercent.toFixed(2)}%
                </span>
              </div>
              <SparklineSvg points={idx.sparklinePoints} positive={up} />
            </div>
          </div>
        );
      })}
    </div>
  );
}
