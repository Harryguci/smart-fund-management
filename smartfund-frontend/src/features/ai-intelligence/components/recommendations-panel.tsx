"use client";

import type { Recommendation } from "@/lib/api/price-forecasting";

type Props = {
  data: Recommendation;
  compact?: boolean;
};

export function RecommendationsPanel({ data, compact = false }: Props) {
  const formatCurrency = (value: number) => {
    return value.toLocaleString(undefined, {
      style: "currency",
      currency: "USD",
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  };

  const getRecommendationStyle = (rec: string) => {
    switch (rec) {
      case "BUY":
        return {
          bg: "bg-emerald-500/10",
          border: "border-emerald-500/30",
          text: "text-emerald-400",
          badge: "bg-emerald-500/20 text-emerald-300",
        };
      case "SELL":
        return {
          bg: "bg-rose-500/10",
          border: "border-rose-500/30",
          text: "text-rose-400",
          badge: "bg-rose-500/20 text-rose-300",
        };
      default:
        return {
          bg: "bg-amber-500/10",
          border: "border-amber-500/30",
          text: "text-amber-400",
          badge: "bg-amber-500/20 text-amber-300",
        };
    }
  };

  const style = getRecommendationStyle(data.recommendation);

  if (compact) {
    return (
      <div className={`p-4 rounded-lg border ${style.bg} ${style.border}`}>
        <div className="flex items-center justify-between mb-2">
          <span className="text-xs text-[var(--mg-text-muted)]">
            AI Recommendation
          </span>
          <span
            className={`text-xs font-bold px-2 py-1 rounded ${style.badge}`}
          >
            {data.recommendation}
          </span>
        </div>
        <div className="grid grid-cols-2 gap-2 text-xs">
          <div>
            <span className="text-[var(--mg-text-muted)]">Target: </span>
            <span className="text-white font-semibold">
              {formatCurrency(data.targetPrice)}
            </span>
          </div>
          <div>
            <span className="text-[var(--mg-text-muted)]">Confidence: </span>
            <span className="text-white font-semibold">
              {Math.round(data.confidence * 100)}%
            </span>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div
      className={`p-5 rounded-lg border ${style.bg} ${style.border} space-y-4`}
    >
      <div className="flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-white">
            AI Recommendation
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)]">{data.symbol}</p>
        </div>
        <span className={`text-lg font-black px-3 py-1 rounded ${style.badge}`}>
          {data.recommendation}
        </span>
      </div>

      <div className="grid grid-cols-3 gap-4">
        <div className="bg-white/[0.02] p-3 rounded-lg text-center">
          <div className="text-xs text-[var(--mg-text-muted)]">
            Target Price
          </div>
          <div className="text-sm font-semibold text-white">
            {formatCurrency(data.targetPrice)}
          </div>
        </div>
        <div className="bg-white/[0.02] p-3 rounded-lg text-center">
          <div className="text-xs text-[var(--mg-text-muted)]">Stop Loss</div>
          <div className="text-sm font-semibold text-white">
            {data.stopLoss ? formatCurrency(data.stopLoss) : "—"}
          </div>
        </div>
        <div className="bg-white/[0.02] p-3 rounded-lg text-center">
          <div className="text-xs text-[var(--mg-text-muted)]">Confidence</div>
          <div className="text-sm font-semibold text-white">
            {Math.round(data.confidence * 100)}%
          </div>
        </div>
      </div>

      <div>
        <h4 className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-2">
          Reasoning
        </h4>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {data.reasoning}
        </p>
      </div>

      <div>
        <h4 className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-2">
          Risk Factors
        </h4>
        <ul className="space-y-1">
          {data.riskFactors.map((factor, idx) => (
            <li
              key={idx}
              className="text-xs text-[var(--mg-text-secondary)] flex items-center"
            >
              <span className="w-1 h-1 bg-rose-400 rounded-full mr-2" />
              {factor}
            </li>
          ))}
        </ul>
      </div>

      <div className="text-xs text-[var(--mg-text-muted)]">
        Time Horizon: {data.timeHorizon} days
      </div>
    </div>
  );
}

// Batch recommendations display
export function BatchRecommendations({ data }: { data: Recommendation[] }) {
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
    <div className="bg-[#0A0E14] border border-white/10 rounded-lg overflow-hidden">
      <div className="bg-white/[0.02] px-5 py-3 border-b border-white/5">
        <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
          AI Recommendations
        </span>
      </div>
      <div className="divide-y divide-white/5">
        {data.map((rec) => (
          <div
            key={rec.symbol}
            className="px-5 py-3 flex items-center justify-between"
          >
            <div>
              <div className="text-sm font-semibold text-white">
                {rec.symbol}
              </div>
              <div className="text-xs text-[var(--mg-text-muted)]">
                Target: ${rec.targetPrice.toFixed(2)}
              </div>
            </div>
            <div className="flex items-center gap-3">
              <div className="text-xs text-[var(--mg-text-muted)]">
                {Math.round(rec.confidence * 100)}%
              </div>
              <span
                className={`text-xs font-bold px-2 py-1 rounded ${
                  rec.recommendation === "BUY"
                    ? "bg-emerald-500/20 text-emerald-300"
                    : rec.recommendation === "SELL"
                      ? "bg-rose-500/20 text-rose-300"
                      : "bg-amber-500/20 text-amber-300"
                }`}
              >
                {rec.recommendation}
              </span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
