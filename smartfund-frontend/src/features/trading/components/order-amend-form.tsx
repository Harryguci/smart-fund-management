"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { MoneyInput } from "@/components/money-input";
import type { TradingOrder } from "@/lib/api/admin/types";
import { orderSideLabel, orderTypeLabel } from "@/features/trading/lib/order-labels";

export function OrderAmendForm(props: {
  order: TradingOrder;
  isLoading: boolean;
  errorMessage: string | null;
  onSubmit: (data: {
    newQuantity?: number | null;
    newLimitPrice?: number | null;
    newStopPrice?: number | null;
    newTimeInForce?: string | null;
    newTrailingStopPercent?: number | null;
    reason?: string | null;
  }) => void;
}) {
  const t = useTranslations("AdminOrders");
  const order = props.order;

  const [newQuantity, setNewQuantity] = React.useState<number | "">(
    order.quantity,
  );
  const [newLimitPrice, setNewLimitPrice] = React.useState<number | "">(
    order.limitPrice ?? "",
  );
  const [newStopPrice, setNewStopPrice] = React.useState<number | "">(
    order.stopPrice ?? "",
  );
  const [newTimeInForce, setNewTimeInForce] = React.useState<string>(
    order.timeInForce ?? "Day",
  );
  const [newTrailingStopPercent, setNewTrailingStopPercent] = React.useState<
    number | ""
  >(order.trailingStopPercent ?? "");
  const [reason, setReason] = React.useState("");

  const isLimitType =
    order.orderType === "Limit" || order.orderType === "StopLimit";
  const isStopType =
    order.orderType === "Stop" ||
    order.orderType === "StopLimit" ||
    order.orderType === "TrailingStop";
  const isTrailingType = order.orderType === "TrailingStop";

  const canSubmit =
    newQuantity !== "" && Number(newQuantity) > 0 && reason.trim().length > 0;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!canSubmit) return;
    props.onSubmit({
      newQuantity: typeof newQuantity !== "number" ? null : Number(newQuantity),
      newLimitPrice: isLimitType
        ? newLimitPrice === ""
          ? null
          : Number(newLimitPrice)
        : null,
      newStopPrice: isStopType
        ? newStopPrice === ""
          ? null
          : Number(newStopPrice)
        : null,
      newTimeInForce:
        order.timeInForce !== newTimeInForce ? newTimeInForce : null,
      newTrailingStopPercent: isTrailingType
        ? newTrailingStopPercent === ""
          ? null
          : Number(newTrailingStopPercent)
        : null,
      reason: reason.trim() || null,
    });
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div>
        <h4 className="text-sm font-bold text-[var(--mg-text-primary)]">
          {t("amendOrderTitle")}
        </h4>
        <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
          {order.symbol} • {orderSideLabel(t, order.side)} •{" "}
          {orderTypeLabel(t, order.orderType)}
        </p>
      </div>

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("labelQuantity")}
        </label>
        <input
          type="number"
          className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
          value={newQuantity === "" ? "" : String(newQuantity)}
          onChange={(e) =>
            setNewQuantity(e.target.value === "" ? "" : Number(e.target.value))
          }
          min={0}
        />
        <p className="text-[10px] text-[var(--mg-text-muted)]">
          {t("currentValue")}: {order.quantity.toLocaleString()}
        </p>
      </div>

      {isLimitType && (
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("limitPrice")}
          </label>
          <MoneyInput
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={newLimitPrice === "" ? "" : newLimitPrice}
            onChange={(raw) => setNewLimitPrice(raw === "" ? "" : Number(raw))}
          />
          {order.limitPrice != null && (
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              {t("currentValue")}: {order.limitPrice.toLocaleString()}
            </p>
          )}
        </div>
      )}

      {isStopType && (
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("stopPrice")}
          </label>
          <MoneyInput
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={newStopPrice === "" ? "" : newStopPrice}
            onChange={(raw) => setNewStopPrice(raw === "" ? "" : Number(raw))}
          />
          {order.stopPrice != null && (
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              {t("currentValue")}: {order.stopPrice.toLocaleString()}
            </p>
          )}
        </div>
      )}

      {isTrailingType && (
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("trailingStopPercent")}
          </label>
          <input
            type="number"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={
              newTrailingStopPercent === "" ? "" : String(newTrailingStopPercent)
            }
            onChange={(e) =>
              setNewTrailingStopPercent(
                e.target.value === "" ? "" : Number(e.target.value),
              )
            }
            min={0}
            max={100}
            step={0.1}
          />
          {order.trailingStopPercent != null && (
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              {t("currentValue")}: {order.trailingStopPercent}%
            </p>
          )}
        </div>
      )}

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("labelTimeInForce")}
        </label>
        <select
          className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
          value={newTimeInForce}
          onChange={(e) => setNewTimeInForce(e.target.value)}
        >
          <option value="Day">{t("tifDay")}</option>
          <option value="GTC">{t("tifGTC")}</option>
          <option value="IOC">{t("tifIOC")}</option>
          <option value="FOK">{t("tifFOK")}</option>
        </select>
      </div>

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("reason")} <span className="text-rose-400">*</span>
        </label>
        <textarea
          className="min-h-16 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          placeholder={t("reasonPlaceholder")}
        />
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
          {props.isLoading ? t("amending") : t("amendOrder")}
        </button>
      </div>
    </form>
  );
}
