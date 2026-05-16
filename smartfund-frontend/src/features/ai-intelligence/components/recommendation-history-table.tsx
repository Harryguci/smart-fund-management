"use client";

import type { RecommendationHistoryItem } from "@/lib/api/price-forecasting";

function formatMoney(value?: number | null) {
  if (value == null || Number.isNaN(value)) return "—";
  return value.toLocaleString(undefined, {
    style: "currency",
    currency: "USD",
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function formatPercent(value?: number | null) {
  if (value == null || Number.isNaN(value)) return "—";
  return `${value >= 0 ? "+" : ""}${value.toFixed(2)}%`;
}

function getOutcomeTone(status?: string | null) {
  switch (status) {
    case "TAKE_PROFIT_HIT":
      return "text-emerald-300 bg-emerald-500/15 border-emerald-400/20";
    case "STOP_LOSS_HIT":
      return "text-rose-300 bg-rose-500/15 border-rose-400/20";
    case "EXPIRED":
      return "text-amber-300 bg-amber-500/15 border-amber-400/20";
    default:
      return "text-[var(--mg-text-secondary)] bg-[var(--mg-bg-subtle)] border-[var(--mg-border)]";
  }
}

export function RecommendationHistoryTable({
  items,
  compact = false,
}: {
  items: RecommendationHistoryItem[];
  compact?: boolean;
}) {
  return (
    <div className="mg-card overflow-hidden">
      <div className="border-b border-[var(--mg-border-ghost)] px-5 py-4">
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">
          Recommendation audit
        </h3>
        <p className="mt-0.5 text-xs text-[var(--mg-text-muted)]">
          Historical signals with stop-loss and take-profit evaluation.
        </p>
      </div>
      <div className="overflow-x-auto">
        <table className="min-w-full text-xs">
          <thead>
            <tr className="border-b border-[var(--mg-border-ghost)]">
              {["Date", "Action", "Target", "Stop", "Take Profit", "Realized", "Outcome"].map((label) => (
                <th
                  key={label}
                  className="px-4 py-3 text-left text-[10px] font-semibold uppercase tracking-wider text-[var(--mg-text-muted)]"
                >
                  {label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-[var(--mg-border-ghost)]">
            {items.length === 0 ? (
              <tr>
                <td colSpan={7} className="px-4 py-8 text-center text-[var(--mg-text-muted)]">
                  No recommendation history yet.
                </td>
              </tr>
            ) : (
              items.slice(0, compact ? 4 : items.length).map((item) => (
                <tr key={item.id} className="transition-colors hover:bg-[var(--mg-surface-hover)]">
                  <td className="px-4 py-3 text-[var(--mg-text-secondary)]">
                    {new Date(item.createdAt).toLocaleString()}
                  </td>
                  <td className="px-4 py-3 font-semibold text-[var(--mg-text-primary)]">
                    {item.recommendation}
                  </td>
                  <td className="px-4 py-3 text-[var(--mg-text-primary)]">
                    {formatMoney(item.targetPrice)}
                  </td>
                  <td className="px-4 py-3 text-[var(--mg-text-primary)]">
                    {formatMoney(item.stopLossPrice)}
                  </td>
                  <td className="px-4 py-3 text-[var(--mg-text-primary)]">
                    {formatMoney(item.takeProfitPrice)}
                  </td>
                  <td
                    className={`px-4 py-3 font-semibold ${
                      (item.realizedReturnPct ?? 0) >= 0 ? "text-emerald-300" : "text-rose-300"
                    }`}
                  >
                    {formatPercent(item.realizedReturnPct)}
                  </td>
                  <td className="px-4 py-3">
                    <span
                      className={`inline-flex rounded-full border px-2.5 py-1 text-[10px] font-semibold ${getOutcomeTone(item.outcomeStatus)}`}
                    >
                      {item.outcomeStatus ?? "OPEN"}
                    </span>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
