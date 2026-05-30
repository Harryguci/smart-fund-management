"use client";

import { useTranslations } from "next-intl";
import type { TradingExecution } from "@/lib/api/admin/types";

export function OrderExecutionsList({
  executions,
  isLoading,
  error,
}: {
  executions: TradingExecution[] | undefined;
  isLoading: boolean;
  error: Error | null;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");

  if (isLoading) {
    return (
      <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
    );
  }

  if (error) {
    return <p className="text-xs text-rose-400">{t("failedExecutions")}</p>;
  }

  if (!executions || executions.length === 0) {
    return (
      <p className="text-xs text-[var(--mg-text-muted)]">{t("noExecutions")}</p>
    );
  }

  return (
    <div className="space-y-2">
      {executions.map((ex) => (
        <div
          key={ex.executionId}
          className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
        >
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-[var(--mg-text-primary)] mg-data">
              {ex.executedQty.toLocaleString()} @{" "}
              {ex.executedPrice.toLocaleString()}
            </span>
            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
              {new Date(ex.executedAt).toLocaleString()}
            </span>
          </div>
          <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
            {tc("recordedBy")} {ex.recordedBy}
            {ex.venue ? ` • ${ex.venue}` : ""}
          </div>
        </div>
      ))}
    </div>
  );
}
