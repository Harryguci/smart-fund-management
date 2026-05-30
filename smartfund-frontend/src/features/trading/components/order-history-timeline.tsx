"use client";

import { useTranslations } from "next-intl";
import type { TradingOrderHistoryEntry } from "@/lib/api/admin/types";
import { orderStatusLabel } from "@/features/trading/lib/order-labels";

export function OrderHistoryTimeline({
  history,
  isLoading,
  error,
}: {
  history: TradingOrderHistoryEntry[] | undefined;
  isLoading: boolean;
  error: Error | null;
}) {
  const t = useTranslations("AdminOrders");

  if (isLoading) {
    return (
      <div className="h-24 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
    );
  }

  if (error) {
    return <p className="text-xs text-rose-400">{t("failedHistory")}</p>;
  }

  if (!history || history.length === 0) {
    return null;
  }

  return (
    <div className="space-y-3">
      {history.map((h) => (
        <div
          key={h.id}
          className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
        >
          <div className="flex items-center justify-between gap-3">
            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {new Date(h.changedAt).toLocaleString()}
            </span>
            <span className="mg-badge mg-badge-accent">
              {h.fromStatus ? orderStatusLabel(t, h.fromStatus) : "—"} →{" "}
              {orderStatusLabel(t, h.toStatus)}
            </span>
          </div>
          <div className="mt-2 text-xs text-[var(--mg-text-secondary)]">
            <span className="font-semibold text-[var(--mg-text-secondary)]">
              {h.changedBy}
            </span>
            {h.note ? (
              <span className="text-[var(--mg-text-muted)]"> • {h.note}</span>
            ) : null}
          </div>
        </div>
      ))}
    </div>
  );
}
