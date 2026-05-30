"use client";

import { useTranslations } from "next-intl";
import type { TradingOrder } from "@/lib/api/admin/types";
import { formatStatusBadge, formatTifBadge } from "@/features/trading/lib/order-workflow";
import {
  assetClassLabel,
  getAssetClassIcon,
  orderSideLabel,
  orderStatusLabel,
  orderTypeLabel,
  tifLabel,
} from "@/features/trading/lib/order-labels";

export function OrderSummaryCard({ order }: { order: TradingOrder }) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");

  return (
    <div className="p-4 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] space-y-3">
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-center gap-2">
          {getAssetClassIcon(order.assetClass)}
          <div>
            <p className="text-sm font-bold text-[var(--mg-text-primary)]">
              {order.symbol}
            </p>
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              {assetClassLabel(t, order.assetClass)} •{" "}
              {order.orderId.slice(0, 8)}
            </p>
          </div>
        </div>
        <span className={`mg-badge ${formatStatusBadge(order.status)}`}>
          {orderStatusLabel(t, order.status)}
        </span>
      </div>

      <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
        <div>
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("portfolio")}
          </p>
          <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data break-all">
            {order.portfolioId}
          </p>
        </div>
        <div className="text-right">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("created")}
          </p>
          <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
            {new Date(order.createdAt).toLocaleString()}
          </p>
          <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
            {t("createdBy", { name: order.createdBy })}
          </p>
        </div>
      </div>

      <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
        <div>
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("order")}
          </p>
          <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
            <span className="font-bold">{orderSideLabel(t, order.side)}</span>{" "}
            <span className="mg-data">{order.quantity.toLocaleString()}</span>{" "}
            <span className="font-bold">{order.symbol}</span>
          </p>
          <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
            {orderTypeLabel(t, order.orderType)}
            {order.orderType === "Limit" && order.limitPrice != null
              ? ` @ ${order.limitPrice.toLocaleString()}`
              : ""}
          </p>
        </div>
        <div className="text-right">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("executed")}
          </p>
          <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
            {order.executedQuantity.toLocaleString()}
          </p>
          <p className="text-[10px] text-[var(--mg-text-muted)] mt-1 mg-data">
            {tc("notional")} {order.executedNotional.toLocaleString()}
          </p>
        </div>
      </div>

      <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
        <div>
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("timeInForce")}
          </p>
          <p className="mt-1">
            <span
              className={`mg-badge text-[10px] ${formatTifBadge(order.timeInForce)}`}
            >
              {order.timeInForce ? tifLabel(t, order.timeInForce) : "—"}
            </span>
          </p>
        </div>
        <div className="text-right">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
            {t("settlementDate")}
          </p>
          <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
            {order.settlementDate
              ? new Date(order.settlementDate).toLocaleDateString()
              : "—"}
          </p>
        </div>
      </div>

      {order.notes && (
        <div className="pt-2 border-t border-[var(--mg-border)]">
          <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] mb-1">
            {t("notes")}
          </p>
          <p className="text-xs text-[var(--mg-text-secondary)]">{order.notes}</p>
        </div>
      )}
    </div>
  );
}
