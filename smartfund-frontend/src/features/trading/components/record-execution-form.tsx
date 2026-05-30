"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { MoneyInput } from "@/components/money-input";
import { getRemainingQty } from "@/features/trading/lib/order-workflow";

export function RecordExecutionForm(props: {
  order: { quantity: number; executedQuantity: number };
  isLoading: boolean;
  errorMessage: string | null;
  onSubmit: (payload: {
    executedQty: number;
    executedPrice: number;
    executedAt: string;
    venue?: string | null;
  }) => void;
}) {
  const t = useTranslations("AdminOrders");
  const remainingQty = getRemainingQty(props.order);

  const [executedQty, setExecutedQty] = React.useState<number | "">("");
  const [executedPrice, setExecutedPrice] = React.useState<number | "">("");
  const [executedAt, setExecutedAt] = React.useState(() =>
    new Date().toISOString().slice(0, 16),
  );
  const [venue, setVenue] = React.useState("");
  const [qtyError, setQtyError] = React.useState<string | null>(null);

  const numericQty = executedQty === "" ? 0 : Number(executedQty);
  const numericPrice = executedPrice === "" ? 0 : Number(executedPrice);

  const canSubmit =
    Number.isFinite(numericQty) &&
    numericQty > 0 &&
    numericQty <= remainingQty &&
    Number.isFinite(numericPrice) &&
    numericPrice > 0 &&
    executedAt.length > 0;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (numericQty > remainingQty) {
      setQtyError(
        `${t("qtyExceedsRemaining")}. ${t("remaining")}: ${remainingQty.toLocaleString()}`,
      );
      return;
    }
    setQtyError(null);
    if (!canSubmit) return;
    props.onSubmit({
      executedQty: numericQty,
      executedPrice: numericPrice,
      executedAt: new Date(executedAt).toISOString(),
      venue: venue.trim() || null,
    });
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div>
        <h4 className="text-sm font-bold text-[var(--mg-text-primary)]">
          {t("executionFormTitle")}
        </h4>
        <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
          {t("remaining")}:{" "}
          <span className="font-bold mg-data">
            {remainingQty.toLocaleString()}
          </span>
        </p>
      </div>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("promptQty")} <span className="text-rose-400">*</span>
          </label>
          <input
            type="number"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={executedQty === "" ? "" : String(executedQty)}
            onChange={(e) => {
              setExecutedQty(
                e.target.value === "" ? "" : Number(e.target.value),
              );
              setQtyError(null);
            }}
            min={0}
            max={remainingQty}
            step="any"
          />
          {qtyError && (
            <p className="text-[10px] text-rose-400">{qtyError}</p>
          )}
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("promptPrice")} <span className="text-rose-400">*</span>
          </label>
          <MoneyInput
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={executedPrice === "" ? "" : executedPrice}
            onChange={(raw) =>
              setExecutedPrice(raw === "" ? "" : Number(raw))
            }
          />
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("executedAt")}
          </label>
          <input
            type="datetime-local"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={executedAt}
            onChange={(e) => setExecutedAt(e.target.value)}
          />
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("venue")}
          </label>
          <input
            type="text"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={venue}
            onChange={(e) => setVenue(e.target.value)}
            placeholder={t("venuePlaceholder")}
          />
        </div>
      </div>

      {props.errorMessage && (
        <p className="text-xs text-rose-400 font-medium">{props.errorMessage}</p>
      )}

      <div className="flex justify-end">
        <button
          type="submit"
          className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
          disabled={!canSubmit || props.isLoading}
        >
          {props.isLoading ? t("recordingExecution") : t("recordExecution")}
        </button>
      </div>
    </form>
  );
}
