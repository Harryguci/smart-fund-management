"use client";

import type { Recommendation } from "@/lib/api/price-forecasting";

type Props = {
  data: Recommendation;
  compact?: boolean;
};

const RECOMMENDATION_LABEL_VI: Record<string, string> = {
  "STRONG BUY": "MUA MẠNH",
  BUY: "MUA",
  HOLD: "GIỮ",
  SELL: "BÁN",
  "STRONG SELL": "BÁN MẠNH",
};

export function RecommendationsPanel({ data, compact = false }: Props) {
  const recommendationLabel =
    RECOMMENDATION_LABEL_VI[data.recommendation] ?? data.recommendation;
  const formatCurrency = (value: number) =>
    value.toLocaleString(undefined, {
      style: "currency",
      currency: "USD",
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });

  const getRecommendationStyle = (rec: string) => {
    switch (rec) {
      case "STRONG BUY":
        return {
          bg: "bg-emerald-500/15",
          border: "border-emerald-400/40",
          badge: "bg-emerald-400/25 text-[var(--mg-success)]",
        };
      case "BUY":
        return {
          bg: "bg-emerald-500/10",
          border: "border-emerald-500/30",
          badge: "bg-emerald-500/20 text-emerald-300",
        };
      case "STRONG SELL":
        return {
          bg: "bg-rose-500/15",
          border: "border-rose-400/40",
          badge: "bg-rose-400/25 text-[var(--mg-danger)]",
        };
      case "SELL":
        return {
          bg: "bg-rose-500/10",
          border: "border-rose-500/30",
          badge: "bg-rose-500/20 text-rose-300",
        };
      default:
        return {
          bg: "bg-amber-500/10",
          border: "border-amber-500/30",
          badge: "bg-amber-500/20 text-amber-300",
        };
    }
  };

  const style = getRecommendationStyle(data.recommendation);

  if (compact) {
    return (
      <div className={`rounded-lg border p-4 ${style.bg} ${style.border}`}>
        <div className="mb-2 flex items-center justify-between">
          <span className="text-xs text-[var(--mg-text-muted)]">Khuyến nghị AI</span>
          <span className={`rounded px-2 py-1 text-xs font-bold ${style.badge}`}>
            {recommendationLabel}
          </span>
        </div>
        <div className="grid grid-cols-2 gap-2 text-xs">
          <div>
            <span className="text-[var(--mg-text-muted)]">Mục tiêu: </span>
            <span className="font-semibold text-[var(--mg-text-primary)]">{formatCurrency(data.targetPrice)}</span>
          </div>
          <div>
            <span className="text-[var(--mg-text-muted)]">Chốt lời: </span>
            <span className="font-semibold text-[var(--mg-text-primary)]">
              {data.takeProfit ? formatCurrency(data.takeProfit) : "—"}
            </span>
          </div>
          <div>
            <span className="text-[var(--mg-text-muted)]">Tin cậy: </span>
            <span className="font-semibold text-[var(--mg-text-primary)]">
              {Math.round(data.confidence * 100)}%
            </span>
          </div>
          <div>
            <span className="text-[var(--mg-text-muted)]">Khung TG: </span>
            <span className="font-semibold text-[var(--mg-text-primary)]">{data.timeHorizon}d</span>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className={`space-y-4 rounded-lg border p-5 ${style.bg} ${style.border}`}>
      <div className="flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">Khuyến nghị AI</h3>
          <p className="text-xs text-[var(--mg-text-muted)]">{data.symbol}</p>
        </div>
        <span className={`rounded px-3 py-1 text-lg font-black ${style.badge}`}>
          {recommendationLabel}
        </span>
      </div>

      <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        <MetricCard label="Giá mục tiêu" value={formatCurrency(data.targetPrice)} />
        <MetricCard
          label="Cắt lỗ"
          value={data.stopLoss ? formatCurrency(data.stopLoss) : "—"}
        />
        <MetricCard
          label="Chốt lời"
          value={data.takeProfit ? formatCurrency(data.takeProfit) : "—"}
        />
        <MetricCard
          label="Độ tin cậy"
          value={`${Math.round(data.confidence * 100)}%`}
        />
      </div>

      <div>
        <h4 className="mb-2 text-xs font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
          Luận giải
        </h4>
        <p className="text-sm text-[var(--mg-text-secondary)]">{data.reasoning}</p>
      </div>

      {data.riskFactors.length > 0 && (
        <div>
          <h4 className="mb-2 text-xs font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]">
            Rủi ro
          </h4>
          <ul className="space-y-1">
            {data.riskFactors.map((factor, idx) => (
              <li
                key={idx}
                className="flex items-center text-xs text-[var(--mg-text-secondary)]"
              >
                <span className="mr-2 h-1 w-1 rounded-full bg-rose-400" />
                {factor}
              </li>
            ))}
          </ul>
        </div>
      )}

      <div className="text-xs text-[var(--mg-text-muted)]">
        Khung thời gian: {data.timeHorizon} ngày
      </div>
    </div>
  );
}

function MetricCard({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg bg-[var(--mg-bg-subtle)] p-3 text-center">
      <div className="text-xs text-[var(--mg-text-muted)]">{label}</div>
      <div className="text-sm font-semibold text-[var(--mg-text-primary)]">{value}</div>
    </div>
  );
}

export function BatchRecommendations({ data }: { data: Recommendation[] }) {
  return (
    <div className="overflow-hidden rounded-lg border border-[var(--mg-border)] bg-[#0A0E14]">
      <div className="border-b border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)] px-5 py-3">
        <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
          AI Recommendations
        </span>
      </div>
      <div className="divide-y divide-[var(--mg-border-ghost)]">
        {data.map((rec) => (
          <div
            key={rec.symbol}
            className="flex items-center justify-between px-5 py-3"
          >
            <div>
              <div className="text-sm font-semibold text-[var(--mg-text-primary)]">{rec.symbol}</div>
              <div className="text-xs text-[var(--mg-text-muted)]">
                Target: ${rec.targetPrice.toFixed(2)}
              </div>
            </div>
            <div className="flex items-center gap-3">
              <div className="text-xs text-[var(--mg-text-muted)]">
                {Math.round(rec.confidence * 100)}%
              </div>
              <span
                className={`rounded px-2 py-1 text-xs font-bold ${
                  rec.recommendation.includes("BUY")
                    ? "bg-emerald-500/20 text-emerald-300"
                    : rec.recommendation.includes("SELL")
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
