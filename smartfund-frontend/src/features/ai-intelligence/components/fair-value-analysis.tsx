"use client";

import { useMemo } from "react";
import type { FairValueResponse } from "@/lib/api/price-forecasting";

type Props = {
  data: FairValueResponse;
  height?: number;
};

export function FairValueAnalysis({ data, height = 200 }: Props) {
  const gaugeData = useMemo(() => {
    const currentPrice = data.currentPrice;
    const fairValue = data.fairValue;
    const upside = data.upside;

    // Calculate gauge value (0-100)
    const gaugeValue = Math.max(0, Math.min(100, (upside + 100) / 2));

    // Determine color based on recommendation
    let color = "#6B7280"; // neutral gray
    if (data.recommendation === "BUY")
      color = "#10B981"; // emerald
    else if (data.recommendation === "SELL") color = "#F43F5E"; // rose

    return { gaugeValue, color, upside, currentPrice, fairValue };
  }, [data]);

  const formatCurrency = (value: number) => {
    return value.toLocaleString(undefined, {
      style: "currency",
      currency: "USD",
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  };

  const formatPercent = (value: number) => {
    return `${value > 0 ? "+" : ""}${value.toFixed(1)}%`;
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">
            Fair Value Analysis
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)]">
            Method: {data.method.toUpperCase()}
          </p>
        </div>
        <div className="text-right">
          <div className="text-xs text-[var(--mg-text-muted)]">
            Current Price
          </div>
          <div className="text-sm font-semibold text-[var(--mg-text-primary)]">
            {formatCurrency(data.currentPrice)}
          </div>
        </div>
      </div>

      <div className="relative">
        <svg width="100%" height={height} className="w-full h-auto">
          <defs>
            <linearGradient id="gaugeGradient" x1="0" y1="0" x2="1" y2="0">
              <stop offset="0%" stopColor="#10B981" />
              <stop offset="50%" stopColor="#F59E0B" />
              <stop offset="100%" stopColor="#F43F5E" />
            </linearGradient>
          </defs>

          {/* Gauge background */}
          <circle
            cx="50%"
            cy="60%"
            r="40%"
            fill="none"
            stroke="rgba(255,255,255,0.1)"
            strokeWidth="8"
          />

          {/* Gauge fill - using simple arc calculation */}
          <path
            d={`M 50% 60% 
                A 40% 40% 0 0 1 ${50 + 40 * Math.cos((gaugeData.gaugeValue / 100) * Math.PI)}% ${60 - 40 * Math.sin((gaugeData.gaugeValue / 100) * Math.PI)}% 
                L 50% 60% Z`}
            fill={gaugeData.color}
            opacity={0.8}
          />

          {/* Needle */}
          <line
            x1="50%"
            y1="60%"
            x2="50%"
            y2="25%"
            stroke="white"
            strokeWidth="2"
            transform={`rotate(${(gaugeData.gaugeValue / 100) * 180 - 90}, 50%, 60%)`}
          />

          {/* Center text */}
          <text
            x="50%"
            y="65%"
            textAnchor="middle"
            className="text-lg font-bold text-[var(--mg-text-primary)]"
          >
            {formatPercent(data.upside)}
          </text>
          <text
            x="50%"
            y="75%"
            textAnchor="middle"
            className="text-xs text-[var(--mg-text-muted)]"
          >
            Upside
          </text>
        </svg>
      </div>

      <div className="grid grid-cols-2 gap-4 text-center">
        <div className="bg-[var(--mg-bg-subtle)] p-3 rounded-lg">
          <div className="text-xs text-[var(--mg-text-muted)]">Fair Value</div>
          <div className="text-sm font-semibold text-emerald-400">
            {formatCurrency(data.fairValue)}
          </div>
        </div>
        <div className="bg-[var(--mg-bg-subtle)] p-3 rounded-lg">
          <div className="text-xs text-[var(--mg-text-muted)]">
            Recommendation
          </div>
          <div
            className={`text-sm font-semibold ${
              data.recommendation === "BUY"
                ? "text-emerald-400"
                : data.recommendation === "SELL"
                  ? "text-rose-400"
                  : "text-amber-400"
            }`}
          >
            {data.recommendation}
          </div>
        </div>
      </div>

      <div className="text-xs text-[var(--mg-text-muted)]">
        Confidence: {Math.round(data.confidenceScore * 100)}%
      </div>
    </div>
  );
}

// Compact version for cards
export function CompactFairValue({ data }: { data: FairValueResponse }) {
  const formatCurrency = (value: number) => {
    return value.toLocaleString(undefined, {
      style: "currency",
      currency: "USD",
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  };

  const formatPercent = (value: number) => {
    return `${value > 0 ? "+" : ""}${value.toFixed(1)}%`;
  };

  const getRecommendationColor = (rec: string) => {
    switch (rec) {
      case "BUY":
        return "text-emerald-400";
      case "SELL":
        return "text-rose-400";
      default:
        return "text-amber-400";
    }
  };

  return (
    <div className="space-y-2">
      <div className="flex justify-between items-center">
        <span className="text-xs text-[var(--mg-text-muted)]">Fair Value</span>
        <span className="text-sm font-semibold text-emerald-400">
          {formatCurrency(data.fairValue)}
        </span>
      </div>
      <div className="flex justify-between items-center">
        <span className="text-xs text-[var(--mg-text-muted)]">Upside</span>
        <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
          {formatPercent(data.upside)}
        </span>
      </div>
      <div className="flex justify-between items-center">
        <span className="text-xs text-[var(--mg-text-muted)]">
          Recommendation
        </span>
        <span
          className={`text-sm font-semibold ${getRecommendationColor(data.recommendation)}`}
        >
          {data.recommendation}
        </span>
      </div>
    </div>
  );
}
