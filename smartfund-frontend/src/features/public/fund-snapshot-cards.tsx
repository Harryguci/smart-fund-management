"use client";

import {
  PUBLIC_FUNDS,
  type FundSnapshot,
} from "@/features/public/public-mock-data";
import { TrendingUp, TrendingDown, Users, DollarSign } from "lucide-react";

function formatCurrency(value: number) {
  if (value >= 1e9) return `$${(value / 1e9).toFixed(2)}B`;
  if (value >= 1e6) return `$${(value / 1e6).toFixed(2)}M`;
  return `$${value.toLocaleString()}`;
}

function MiniNavChart({ history }: { history: FundSnapshot["navHistory"] }) {
  if (history.length < 2) return null;
  const w = 100;
  const h = 32;
  const min = Math.min(...history.map((d) => d.nav));
  const max = Math.max(...history.map((d) => d.nav));
  const range = max - min || 1;
  const pts = history.map((d, i) => {
    const x = (i / (history.length - 1)) * w;
    const y = h - ((d.nav - min) / range) * (h - 4) - 2;
    return `${x},${y}`;
  });
  const d = `M${pts[0]} L${pts.slice(1).join(" L")}`;
  const last = history[history.length - 1].nav;
  const first = history[0].nav;
  const positive = last >= first;
  const color = positive ? "#96dea1" : "#ff8b88";
  return (
    <svg width={w} height={h} viewBox={`0 0 ${w} ${h}`} className="shrink-0">
      <path
        d={d}
        fill="none"
        stroke={color}
        strokeWidth={1.8}
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export function FundSnapshotCards() {
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
      {PUBLIC_FUNDS.map((fund) => {
        const up = fund.aumChange1d >= 0;
        const TrendIcon = up ? TrendingUp : TrendingDown;
        const trendColor = up
          ? "text-[var(--mg-success)]"
          : "text-[var(--mg-danger)]";
        return (
          <div
            key={fund.fundId}
            className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)] flex flex-col gap-4"
          >
            {/* Header */}
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0">
                <div className="flex items-center gap-2">
                  <span className="text-[10px] font-bold text-[var(--mg-accent-start)] uppercase tracking-wider bg-[var(--mg-accent-start)]/10 px-2 py-0.5 rounded-full">
                    {fund.code}
                  </span>
                  <span className="text-[10px] text-[var(--mg-text-muted)]">
                    {fund.category}
                  </span>
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mt-1.5 truncate">
                  {fund.name}
                </h3>
              </div>
              <MiniNavChart history={fund.navHistory} />
            </div>

            {/* Key metrics */}
            <div className="grid grid-cols-3 gap-3">
              <div>
                <p className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold">
                  NAV
                </p>
                <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
                  ${fund.nav.toFixed(2)}
                </p>
                <p className="text-[10px] text-[var(--mg-text-muted)]">
                  {fund.navDate}
                </p>
              </div>
              <div>
                <p className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold">
                  AUM
                </p>
                <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
                  {formatCurrency(fund.aum)}
                </p>
                <span
                  className={`inline-flex items-center gap-0.5 text-[11px] font-semibold ${trendColor}`}
                >
                  <TrendIcon size={10} />
                  {fund.aumChange1d >= 0 ? "+" : ""}
                  {fund.aumChange1d.toFixed(2)}%
                </span>
              </div>
              <div>
                <p className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold">
                  Investors
                </p>
                <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data flex items-center gap-1">
                  <Users size={14} className="text-[var(--mg-text-muted)]" />
                  {fund.investorCount.toLocaleString()}
                </p>
                <p className="text-[10px] text-[var(--mg-text-muted)]">
                  Cash: {fund.cashPercentage}%
                </p>
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
}
