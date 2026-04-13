"use client";

import type { QuoteHistoryPoint } from "@/lib/api/market-data";

type Props = {
  points: QuoteHistoryPoint[];
  className?: string;
};

export function MiniQuoteSparkline({ points, className = "" }: Props) {
  const ordered = points.slice().reverse();
  if (ordered.length < 2) {
    return <div className={`h-10 w-full rounded-md bg-white/[0.03] ${className}`} />;
  }

  const width = 120;
  const height = 40;
  const pad = 2;
  const prices = ordered.map((p) => p.lastPrice);
  const min = Math.min(...prices);
  const max = Math.max(...prices);
  const span = max - min || 1;
  const first = ordered[0]!.lastPrice;
  const last = ordered[ordered.length - 1]!.lastPrice;
  const up = last >= first;
  const stroke = up ? "rgb(52 211 153)" : "rgb(248 113 113)";

  const stepX = ordered.length > 1 ? (width - pad * 2) / (ordered.length - 1) : 0;
  const pathD = ordered
    .map((p, i) => {
      const x = pad + stepX * i;
      const y = height - pad - ((p.lastPrice - min) / span) * (height - pad * 2);
      return `${i === 0 ? "M" : "L"} ${x} ${y}`;
    })
    .join(" ");

  return (
    <svg
      viewBox={`0 0 ${width} ${height}`}
      className={`h-10 w-full max-w-[140px] ${className}`}
      preserveAspectRatio="none"
      aria-hidden
    >
      <path d={pathD} fill="none" stroke={stroke} strokeWidth={1.5} strokeLinecap="round" vectorEffect="non-scaling-stroke" />
    </svg>
  );
}
