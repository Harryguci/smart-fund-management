"use client";

import * as React from "react";
import Link from "next/link";
import type { Route } from "next";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Modal } from "antd";
import {
  Plus,
  Filter,
  AlertTriangle,
  XCircle,
  Wallet,
} from "lucide-react";
import { usePermissions } from "@/lib/auth/permissions";
import {
  cancelExpiredTifOrders,
  getSettlementBatches,
  getUnsettledOrders,
} from "@/lib/api/admin/trading";
import type {
  TradingOrder,
  TradingOrderStatus,
  SettlementBatchDto,
} from "@/lib/api/admin/types";
import { useTradingOrders } from "@/features/trading/queries/use-trading-orders";
import {
  STATUS_OPTIONS,
  formatStatusBadge,
  formatTifBadge,
} from "@/features/trading/lib/order-workflow";
import {
  getAssetClassIcon,
  orderSideLabel,
  orderStatusLabel,
  orderTypeLabel,
  settlementStatusLabel,
  tifLabel,
} from "@/features/trading/lib/order-labels";

export default function AdminOrdersPage() {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const router = useRouter();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();
  const { hasPermission } = usePermissions();

  const canCreate = hasPermission("SmartFund.Portfolio.Orders.Create");
  const canView =
    hasPermission("SmartFund.Portfolio.Orders.View") ||
    hasPermission("SmartFund.Portfolio.Orders");

  const [status, setStatus] = React.useState<TradingOrderStatus | "">("");
  const [symbol, setSymbol] = React.useState<string>("");
  const [portfolioId, setPortfolioId] = React.useState<string>("");
  const [showSettlements, setShowSettlements] = React.useState(false);
  const [showUnsettled, setShowUnsettled] = React.useState(false);

  const ordersQuery = useTradingOrders({
    status: status || undefined,
    symbol: symbol || undefined,
    portfolioId: portfolioId || undefined,
    page: 1,
    pageSize: 100,
  });

  const settlementBatchesQuery = useQuery({
    queryKey: ["admin", "trading", "settlement-batches"],
    queryFn: () => getSettlementBatches(accessToken ?? ""),
    enabled: showSettlements && !!accessToken,
  });

  const unsettledOrdersQuery = useQuery({
    queryKey: ["admin", "trading", "orders", "unsettled"],
    queryFn: () => getUnsettledOrders(accessToken ?? ""),
    enabled: showUnsettled && !!accessToken,
  });

  const cancelExpiredTifMutation = useMutation({
    mutationFn: () => cancelExpiredTifOrders(accessToken ?? ""),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
    },
  });

  const openOrder = (orderId: string) => {
    router.push(`/admin/orders/${orderId}` as Route);
  };

  const confirmCancelExpired = () => {
    Modal.confirm({
      title: t("cancelExpired"),
      content: t("confirmCancelExpired"),
      okText: t("cancelExpired"),
      cancelText: tc("cancel"),
      okButtonProps: { danger: true },
      onOk: () => cancelExpiredTifMutation.mutateAsync(),
    });
  };

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              {t("subtitle")}
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {canCreate && (
              <Link
                href={"/admin/orders/new" as Route}
                className="mg-button mg-button-primary h-10 px-4 text-sm font-bold inline-flex items-center gap-2"
              >
                <Plus className="w-4 h-4" />
                {t("newOrder")}
              </Link>
            )}
            <button
              onClick={() => setShowSettlements(!showSettlements)}
              className={`mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 ${showSettlements ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]" : ""}`}
            >
              <Wallet className="w-4 h-4" />
              {t("settlements")}
            </button>
            <button
              onClick={() => setShowUnsettled(!showUnsettled)}
              className={`mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 ${showUnsettled ? "bg-amber-500/20 text-amber-400" : ""}`}
            >
              <AlertTriangle className="w-4 h-4" />
              {t("unsettledOrders")}
            </button>
            <button
              className="mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 disabled:opacity-50"
              disabled={cancelExpiredTifMutation.isPending}
              onClick={confirmCancelExpired}
            >
              <XCircle className="w-4 h-4" />
              {t("cancelExpired")}
            </button>
          </div>
        </div>
      </div>

      {!canView && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">
            {t("noViewPermission")}
          </p>
        </div>
      )}

      {showSettlements && (
        <div className="mg-card">
          <div className="flex items-center justify-between mb-4">
            <div className="flex items-center gap-2">
              <Wallet className="w-4 h-4 text-[var(--mg-text-muted)]" />
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                {t("settlementBatches")}
              </h3>
            </div>
            {settlementBatchesQuery.isLoading && (
              <div className="w-5 h-5 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
            )}
          </div>
          {settlementBatchesQuery.error && (
            <p className="text-xs text-rose-400">
              {t("failedSettlementBatches")}
            </p>
          )}
          {settlementBatchesQuery.data?.length === 0 && (
            <p className="text-xs text-[var(--mg-text-muted)]">
              {t("noSettlementBatches")}
            </p>
          )}
          {(settlementBatchesQuery.data?.length ?? 0) > 0 && (
            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                <thead className="bg-[var(--mg-bg-subtle)]">
                  <tr>
                    <th className="px-4 py-3 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colBatchId")}
                    </th>
                    <th className="px-4 py-3 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colBatchType")}
                    </th>
                    <th className="px-4 py-3 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colSettlement")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colTotalAmount")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colItems")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colSettled")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colStatus")}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                  {settlementBatchesQuery.data
                    ?.slice(0, 10)
                    .map((batch: SettlementBatchDto) => (
                      <tr
                        key={batch.batchId}
                        className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                      >
                        <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-primary)]">
                          {batch.batchId.slice(0, 8)}
                        </td>
                        <td className="px-4 py-3 text-xs text-[var(--mg-text-secondary)]">
                          {batch.batchType}
                        </td>
                        <td className="px-4 py-3 text-xs text-[var(--mg-text-secondary)]">
                          {new Date(batch.settlementDate).toLocaleDateString()}
                        </td>
                        <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                          {batch.totalSettlementAmount.toLocaleString(undefined, {
                            minimumFractionDigits: 2,
                          })}
                        </td>
                        <td className="px-4 py-3 text-right text-xs text-[var(--mg-text-secondary)]">
                          {batch.totalItems}
                        </td>
                        <td className="px-4 py-3 text-right text-xs text-[var(--mg-text-secondary)]">
                          {batch.settledItems}/{batch.totalItems}
                        </td>
                        <td className="px-4 py-3 text-right">
                          <span
                            className={`mg-badge ${
                              batch.status === "Settled"
                                ? "mg-badge-success"
                                : batch.status === "Failed"
                                  ? "bg-rose-500/10 text-rose-400"
                                  : batch.status === "PartiallySettled"
                                    ? "bg-amber-500/10 text-amber-400"
                                    : "mg-badge-accent"
                            }`}
                          >
                            {settlementStatusLabel(t, batch.status)}
                          </span>
                        </td>
                      </tr>
                    ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {showUnsettled && (
        <div className="mg-card border border-amber-500/20">
          <div className="flex items-center justify-between mb-4">
            <div className="flex items-center gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-400" />
              <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                {t("unsettledOrders")}
              </h3>
            </div>
            <button
              className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
              onClick={() => setShowUnsettled(false)}
            >
              {tc("close")}
            </button>
          </div>
          {unsettledOrdersQuery.isLoading && (
            <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
          )}
          {unsettledOrdersQuery.error && (
            <p className="text-xs text-rose-400">{t("failedUnsettledOrders")}</p>
          )}
          {unsettledOrdersQuery.data?.length === 0 && (
            <p className="text-xs text-[var(--mg-text-muted)]">
              {t("noUnsettledOrders")}
            </p>
          )}
          {(unsettledOrdersQuery.data?.length ?? 0) > 0 && (
            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                <thead className="bg-[var(--mg-bg-subtle)]">
                  <tr>
                    <th className="px-4 py-3 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colOrder")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colSide")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colQty")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colStatus")}
                    </th>
                    <th className="px-4 py-3 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      {t("colSettlement")}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                  {unsettledOrdersQuery.data?.map((order: TradingOrder) => (
                    <tr
                      key={order.orderId}
                      className="hover:bg-[var(--mg-surface-hover)] transition-colors cursor-pointer"
                      onClick={() => openOrder(order.orderId)}
                    >
                      <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-primary)]">
                        {order.symbol}
                        <div className="text-[10px] text-[var(--mg-text-muted)]">
                          {order.orderId.slice(0, 8)}
                        </div>
                      </td>
                      <td className="px-4 py-3 text-right">
                        {orderSideLabel(t, order.side)}
                      </td>
                      <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                        {order.quantity.toLocaleString()}
                      </td>
                      <td className="px-4 py-3 text-right">
                        <span
                          className={`mg-badge ${formatStatusBadge(order.status)}`}
                        >
                          {orderStatusLabel(t, order.status)}
                        </span>
                      </td>
                      <td className="px-4 py-3 text-right text-xs text-[var(--mg-text-secondary)]">
                        {order.settlementDate
                          ? new Date(order.settlementDate).toLocaleDateString()
                          : "—"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {canView && (
        <div className="mg-card p-4">
          <div className="flex items-center gap-2 mb-3">
            <Filter className="w-4 h-4 text-[var(--mg-text-muted)]" />
            <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
              {t("filters")}
            </span>
          </div>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
            <select
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={status}
              onChange={(e) =>
                setStatus(e.target.value as TradingOrderStatus | "")
              }
            >
              <option value="">{t("allStatuses")}</option>
              {STATUS_OPTIONS.map((s) => (
                <option key={s} value={s}>
                  {orderStatusLabel(t, s)}
                </option>
              ))}
            </select>
            <input
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={symbol}
              onChange={(e) => setSymbol(e.target.value)}
              placeholder={t("placeholderSymbol")}
            />
            <input
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={portfolioId}
              onChange={(e) => setPortfolioId(e.target.value)}
              placeholder={t("placeholderPortfolio")}
            />
          </div>
        </div>
      )}

      {canView && (
        <div className="mg-card p-0 overflow-hidden">
          <div className="bg-[var(--mg-bg-subtle)] px-6 py-3 border-b border-[var(--mg-border-ghost)] flex items-center justify-between">
            <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
              {t("orders")}
            </span>
            <span className="mg-badge mg-badge-accent font-bold">
              {t("records", { count: ordersQuery.data?.length ?? 0 })}
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
              <thead className="bg-[var(--mg-bg-subtle)]">
                <tr>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colOrder")}
                  </th>
                  <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colSide")}
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colQty")}
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colExecuted")}
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colType")}
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colTif")}
                  </th>
                  <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                    {t("colStatus")}
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                {ordersQuery.isLoading && (
                  <tr>
                    <td colSpan={7} className="px-6 py-20 text-center">
                      <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin mb-3" />
                      <span className="text-xs text-[var(--mg-text-muted)] font-bold uppercase tracking-widest">
                        {t("loading")}
                      </span>
                    </td>
                  </tr>
                )}
                {ordersQuery.error && (
                  <tr>
                    <td
                      colSpan={7}
                      className="px-6 py-20 text-center text-sm text-rose-400 font-medium"
                    >
                      {t("failedOrders")}
                    </td>
                  </tr>
                )}
                {!ordersQuery.isLoading && ordersQuery.data?.length === 0 && (
                  <tr>
                    <td
                      colSpan={7}
                      className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium"
                    >
                      {t("noOrders")}
                    </td>
                  </tr>
                )}
                {ordersQuery.data?.map((order) => (
                  <tr
                    key={order.orderId}
                    className="transition-all duration-200 cursor-pointer group hover:bg-[var(--mg-surface-hover)]"
                    onClick={() => openOrder(order.orderId)}
                  >
                    <td className="px-6 py-5 align-middle">
                      <div className="flex flex-col">
                        <span className="flex items-center gap-1.5 text-sm font-bold text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors">
                          {getAssetClassIcon(order.assetClass)}
                          {order.symbol}
                        </span>
                        <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                          {order.orderId.slice(0, 8)} •{" "}
                          {new Date(order.createdAt).toLocaleString()}
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-5 align-middle">
                      <span
                        className={`mg-badge ${
                          order.side === "Buy"
                            ? "bg-[var(--mg-success)]/10 text-[var(--mg-success)] border border-[var(--mg-border)]"
                            : "bg-orange-500/10 text-orange-400 border border-orange-500/20"
                        }`}
                      >
                        {orderSideLabel(t, order.side)}
                      </span>
                    </td>
                    <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                      {order.quantity.toLocaleString()}
                    </td>
                    <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                      {order.executedQuantity.toLocaleString()}
                    </td>
                    <td className="px-6 py-5 text-right align-middle text-xs font-bold text-[var(--mg-text-secondary)]">
                      {orderTypeLabel(t, order.orderType)}
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span
                        className={`mg-badge text-[10px] ${formatTifBadge(order.timeInForce)}`}
                      >
                        {order.timeInForce
                          ? tifLabel(t, order.timeInForce)
                          : "—"}
                      </span>
                    </td>
                    <td className="px-6 py-5 text-right align-middle">
                      <span
                        className={`mg-badge ${formatStatusBadge(order.status)}`}
                      >
                        {orderStatusLabel(t, order.status)}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </section>
  );
}
