"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Plus, Filter, History } from "lucide-react";
import { usePermissions } from "@/lib/auth/permissions";
import { approveTradingOrder, cancelTradingOrder, createTradingOrder, rejectTradingOrder, submitTradingOrder } from "@/lib/api/admin/trading";
import type { TradingOrder, TradingOrderStatus } from "@/lib/api/admin/types";
import { useTradingOrderHistory, useTradingOrders } from "@/features/trading/queries/use-trading-orders";
import { useRecordTradingExecutionMutation, useTradingExecutions } from "@/features/trading/queries/use-trading-executions";
import { useTradingPositions } from "@/features/trading/queries/use-trading-positions";
import { useTradingPortfolioValuationPreviewMutation } from "@/features/trading/queries/use-trading-valuation";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useTradingPortfolios } from "@/features/trading/queries/use-trading-portfolios";
import { Select } from "antd";

const STATUS_OPTIONS: TradingOrderStatus[] = [
  "Draft",
  "Submitted",
  "Approved",
  "Rejected",
  "PartiallyExecuted",
  "Completed",
  "Cancelled",
];

function formatStatusBadge(status: TradingOrderStatus) {
  switch (status) {
    case "Approved":
    case "Completed":
      return "mg-badge-success";
    case "Rejected":
    case "Cancelled":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    case "Submitted":
      return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    case "PartiallyExecuted":
      return "bg-sky-500/10 text-sky-400 border border-sky-500/20";
    default:
      return "mg-badge-accent";
  }
}

export default function AdminOrdersPage() {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();
  const { hasPermission } = usePermissions();

  const canCreate = hasPermission("SmartFund.Portfolio.Orders.Create");
  const canView = hasPermission("SmartFund.Portfolio.Orders.View") || hasPermission("SmartFund.Portfolio.Orders");
  const canSubmit = hasPermission("SmartFund.Portfolio.Orders.Submit");
  const canApprove = hasPermission("SmartFund.Portfolio.Orders.Approve");
  const canReject = hasPermission("SmartFund.Portfolio.Orders.Reject");
  const canCancel = hasPermission("SmartFund.Portfolio.Orders.Cancel");
  const canRecordExecution = hasPermission("SmartFund.Portfolio.Executions.Record");
  const canViewPositions = hasPermission("SmartFund.Portfolio.Positions.View");

  const [status, setStatus] = React.useState<TradingOrderStatus | "">("");
  const [symbol, setSymbol] = React.useState<string>("");
  const [portfolioId, setPortfolioId] = React.useState<string>("");
  const [selectedOrder, setSelectedOrder] = React.useState<TradingOrder | null>(null);
  const [isCreateOpen, setIsCreateOpen] = React.useState(false);

  const ordersQuery = useTradingOrders({
    status: status || undefined,
    symbol: symbol || undefined,
    portfolioId: portfolioId || undefined,
    page: 1,
    pageSize: 100,
  });

  const historyQuery = useTradingOrderHistory(selectedOrder?.orderId ?? null);
  const executionsQuery = useTradingExecutions(selectedOrder?.orderId ?? null);
  const recordExecutionMutation = useRecordTradingExecutionMutation(selectedOrder?.orderId ?? null);
  const positionsQuery = useTradingPositions(
    selectedOrder && canViewPositions ? selectedOrder.portfolioId : null,
  );
  const valuationMutation = useTradingPortfolioValuationPreviewMutation(
    selectedOrder && canViewPositions ? selectedOrder.portfolioId : null,
  );

  const createMutation = useMutation({
    mutationFn: async (payload: {
      portfolioId: string;
      side: "Buy" | "Sell";
      symbol: string;
      orderType: "Market" | "Limit";
      quantity: number;
      limitPrice?: number | null;
      notes?: string | null;
    }) => createTradingOrder(accessToken ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "trading", "orders"] });
      setIsCreateOpen(false);
    },
  });

  const transitionMutation = useMutation({
    mutationFn: async (action: { type: "submit" | "approve" | "reject" | "cancel"; orderId: string; reason?: string | null }) => {
      const token = accessToken ?? "";
      switch (action.type) {
        case "submit":
          return submitTradingOrder(token, action.orderId);
        case "approve":
          return approveTradingOrder(token, action.orderId);
        case "reject":
          return rejectTradingOrder(token, action.orderId, action.reason);
        case "cancel":
          return cancelTradingOrder(token, action.orderId, action.reason);
      }
    },
    onSuccess: (updated) => {
      queryClient.invalidateQueries({ queryKey: ["admin", "trading", "orders"] });
      queryClient.invalidateQueries({ queryKey: ["admin", "trading", "orders", updated.orderId, "history"] });
      setSelectedOrder(updated);
    },
  });

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="text-2xl font-bold text-white tracking-tight">{t("title")}</h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
          </div>
          {canCreate && (
            <button
              onClick={() => setIsCreateOpen(true)}
              className="mg-button mg-button-primary h-10 px-4 text-sm font-bold inline-flex items-center gap-2"
            >
              <Plus className="w-4 h-4" />
              {t("newOrder")}
            </button>
          )}
        </div>
      </div>

      {!canView && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">{t("noViewPermission")}</p>
        </div>
      )}

      {canView && (
        <div className="flex flex-wrap items-center gap-4 bg-white/5 p-5 rounded-2xl border border-white/5">
          <div className="flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            <Filter className="w-3 h-3" />
            {t("filters")}
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <select
              className="h-10 bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={status}
              onChange={(e) => setStatus((e.target.value as TradingOrderStatus) || "")}
            >
              <option value="">{t("allStatuses")}</option>
              {STATUS_OPTIONS.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>

            <input
              type="text"
              placeholder={t("placeholderSymbol")}
              className="h-10 w-[200px] bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={symbol}
              onChange={(e) => setSymbol(e.target.value)}
            />

            <input
              type="text"
              placeholder={t("placeholderPortfolio")}
              className="h-10 w-[260px] bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={portfolioId}
              onChange={(e) => setPortfolioId(e.target.value)}
            />
          </div>
        </div>
      )}

      {canView && (
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_420px]">
          <div className="mg-card p-0 overflow-hidden">
            <div className="bg-white/[0.02] px-6 py-3 border-b border-white/5 flex items-center justify-between">
              <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                {t("orders")}
              </span>
              <span className="mg-badge mg-badge-accent font-bold">
                {t("records", { count: ordersQuery.data?.length ?? 0 })}
              </span>
            </div>

            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-white/5">
                <thead className="bg-white/[0.01]">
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
                      {t("colStatus")}
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-white/5 bg-transparent">
                  {ordersQuery.isLoading && (
                    <tr>
                      <td colSpan={6} className="px-6 py-20 text-center">
                        <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin mb-3" />
                        <span className="text-xs text-[var(--mg-text-muted)] font-bold uppercase tracking-widest">
                          {t("loading")}
                        </span>
                      </td>
                    </tr>
                  )}
                  {ordersQuery.error && (
                    <tr>
                      <td colSpan={6} className="px-6 py-20 text-center text-sm text-rose-400 font-medium">
                        {t("failedOrders")}
                      </td>
                    </tr>
                  )}
                  {!ordersQuery.isLoading && ordersQuery.data?.length === 0 && (
                    <tr>
                      <td colSpan={6} className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium">
                        {t("noOrders")}
                      </td>
                    </tr>
                  )}
                  {ordersQuery.data?.map((order) => {
                    const isSelected = selectedOrder?.orderId === order.orderId;
                    return (
                      <tr
                        key={order.orderId}
                        className={`transition-all duration-200 cursor-pointer group ${
                          isSelected ? "bg-[var(--mg-accent-start)]/10" : "hover:bg-white/[0.03]"
                        }`}
                        onClick={() => setSelectedOrder(order)}
                      >
                        <td className="px-6 py-5 align-middle">
                          <div className="flex flex-col">
                            <span className="text-sm font-bold text-white group-hover:text-[var(--mg-accent-start)] transition-colors">
                              {order.symbol}
                            </span>
                            <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                              {order.orderId.slice(0, 8)} • {new Date(order.createdAt).toLocaleString()}
                            </span>
                          </div>
                        </td>
                        <td className="px-6 py-5 align-middle">
                          <span
                            className={`mg-badge ${
                              order.side === "Buy"
                                ? "bg-[var(--mg-success)]/10 text-[var(--mg-success)] border border-white/10"
                                : "bg-orange-500/10 text-orange-400 border border-orange-500/20"
                            }`}
                          >
                            {order.side}
                          </span>
                        </td>
                        <td className="px-6 py-5 text-right align-middle text-sm font-bold text-white mg-data">
                          {order.quantity.toLocaleString()}
                        </td>
                        <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                          {order.executedQuantity.toLocaleString()}
                        </td>
                        <td className="px-6 py-5 text-right align-middle text-xs font-bold text-[var(--mg-text-secondary)]">
                          {order.orderType}
                          {order.orderType === "Limit" && order.limitPrice != null && (
                            <div className="text-[10px] text-[var(--mg-text-muted)] font-semibold mt-1 mg-data">
                              @ {order.limitPrice.toLocaleString()}
                            </div>
                          )}
                        </td>
                        <td className="px-6 py-5 text-right align-middle">
                          <span className={`mg-badge ${formatStatusBadge(order.status)}`}>
                            {order.status}
                          </span>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>

          <div className="space-y-6">
            <div className="mg-card">
              <div className="flex items-center justify-between mb-4">
                <div className="flex items-center gap-2">
                  <History className="w-4 h-4 text-[var(--mg-text-muted)]" />
                  <h3 className="text-sm font-bold text-white tracking-tight">{t("orderHistory")}</h3>
                </div>
                {selectedOrder && (
                  <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    {selectedOrder.symbol}
                  </span>
                )}
              </div>

              {selectedOrder && (
                <div className="mb-4 p-4 rounded-2xl bg-white/5 border border-white/10 space-y-3">
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("portfolio")}
                      </p>
                      <p className="mt-1 text-xs text-white/90 mg-data break-all">
                        {selectedOrder.portfolioId}
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("created")}
                      </p>
                      <p className="mt-1 text-xs text-white/90 mg-data">
                        {new Date(selectedOrder.createdAt).toLocaleString()}
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                        {t("createdBy", { name: selectedOrder.createdBy })}
                      </p>
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3 pt-2 border-t border-white/10">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("order")}
                      </p>
                      <p className="mt-1 text-xs text-white/90">
                        <span className="font-bold">{selectedOrder.side}</span>{" "}
                        <span className="mg-data">{selectedOrder.quantity.toLocaleString()}</span>{" "}
                        <span className="font-bold">{selectedOrder.symbol}</span>
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                        {selectedOrder.orderType}
                        {selectedOrder.orderType === "Limit" && selectedOrder.limitPrice != null
                          ? ` @ ${selectedOrder.limitPrice.toLocaleString()}`
                          : ""}
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("executed")}
                      </p>
                      <p className="mt-1 text-xs text-white/90 mg-data">
                        {selectedOrder.executedQuantity.toLocaleString()}
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1 mg-data">
                        {tc("notional")} {selectedOrder.executedNotional.toLocaleString()}
                      </p>
                    </div>
                  </div>

                  <div className="flex items-center justify-between">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      {t("actions")}
                    </span>
                    <span className={`mg-badge ${formatStatusBadge(selectedOrder.status)}`}>{selectedOrder.status}</span>
                  </div>

                  <div className="grid grid-cols-2 gap-2">
                    <button
                      className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canSubmit && selectedOrder.status === "Draft")
                      }
                      onClick={() => transitionMutation.mutate({ type: "submit", orderId: selectedOrder.orderId })}
                    >
                      {t("submit")}
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canApprove && selectedOrder.status === "Submitted")
                      }
                      onClick={() => transitionMutation.mutate({ type: "approve", orderId: selectedOrder.orderId })}
                    >
                      {t("approve")}
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canReject && selectedOrder.status === "Submitted")
                      }
                      onClick={() => {
                        const reason = window.prompt(t("promptReject")) ?? "";
                        transitionMutation.mutate({ type: "reject", orderId: selectedOrder.orderId, reason });
                      }}
                    >
                      {t("reject")}
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold text-rose-300 hover:text-rose-200 hover:bg-rose-500/10 disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canCancel && ["Draft", "Submitted", "Approved"].includes(selectedOrder.status))
                      }
                      onClick={() => {
                        const reason = window.prompt(t("promptCancel")) ?? "";
                        transitionMutation.mutate({ type: "cancel", orderId: selectedOrder.orderId, reason });
                      }}
                    >
                      {t("cancel")}
                    </button>
                  </div>

                  {transitionMutation.error && (
                    <p className="text-xs text-rose-400 font-medium">{t("actionFailed")}</p>
                  )}
                </div>
              )}

              {!selectedOrder && (
                <p className="text-xs text-[var(--mg-text-muted)]">{t("selectOrderHint")}</p>
              )}

              {selectedOrder && (
                <div className="mb-5">
                  <div className="flex items-center justify-between mb-2">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      {t("executions")}
                    </span>
                    {canRecordExecution &&
                      ["Approved", "PartiallyExecuted"].includes(selectedOrder.status) && (
                        <button
                          className="mg-button mg-button-primary h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                          disabled={recordExecutionMutation.isPending}
                          onClick={() => {
                            const qtyRaw = window.prompt(t("promptQty")) ?? "";
                            const priceRaw = window.prompt(t("promptPrice")) ?? "";
                            const executedQty = Number(qtyRaw);
                            const executedPrice = Number(priceRaw);
                            if (!Number.isFinite(executedQty) || executedQty <= 0) return;
                            if (!Number.isFinite(executedPrice) || executedPrice <= 0) return;
                            recordExecutionMutation.mutate({
                              executedQty,
                              executedPrice,
                              executedAt: new Date().toISOString(),
                              venue: null,
                            });
                          }}
                        >
                          {t("recordExecution")}
                        </button>
                      )}
                  </div>

                  {executionsQuery.isLoading && (
                    <div className="h-16 w-full animate-pulse rounded-xl bg-white/5" />
                  )}
                  {executionsQuery.error && (
                    <p className="text-xs text-rose-400">{t("failedExecutions")}</p>
                  )}
                  {executionsQuery.data && executionsQuery.data.length === 0 && (
                    <p className="text-xs text-[var(--mg-text-muted)]">{t("noExecutions")}</p>
                  )}
                  {executionsQuery.data && executionsQuery.data.length > 0 && (
                    <div className="space-y-2">
                      {executionsQuery.data.map((ex) => (
                        <div key={ex.executionId} className="p-3 rounded-xl bg-white/5 border border-white/10">
                          <div className="flex items-center justify-between">
                            <span className="text-xs font-bold text-white mg-data">
                              {ex.executedQty.toLocaleString()} @ {ex.executedPrice.toLocaleString()}
                            </span>
                            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                              {new Date(ex.executedAt).toLocaleString()}
                            </span>
                          </div>
                          <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                            {tc("recordedBy")} {ex.recordedBy}
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                  {recordExecutionMutation.error && (
                    <p className="mt-2 text-xs text-rose-400">{t("failedRecordExecution")}</p>
                  )}
                </div>
              )}

              {selectedOrder && canViewPositions && (
                <div className="mb-6">
                  <div className="flex items-center justify-between mb-2">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      {t("portfolioPositions")}
                    </span>
                    <div className="flex items-center gap-2">
                      <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {selectedOrder.portfolioId.slice(0, 8)}
                      </span>
                      <button
                        className="mg-button h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                        disabled={valuationMutation.isPending}
                        onClick={() => valuationMutation.mutate()}
                      >
                        {t("valuationPreview")}
                      </button>
                    </div>
                  </div>

                  {valuationMutation.data && (
                    <div className="mb-3 p-3 rounded-xl bg-white/5 border border-white/10">
                      <div className="flex items-center justify-between">
                        <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {t("totalValueAsOf", { time: new Date(valuationMutation.data.asOf).toLocaleTimeString() })}
                        </span>
                        <span className="text-sm font-bold text-white mg-data">
                          {valuationMutation.data.totalValue.toLocaleString(undefined, {
                            style: "currency",
                            currency: valuationMutation.data.currency,
                            maximumFractionDigits: 0,
                          })}
                        </span>
                      </div>
                      {valuationMutation.data.usedStaleQuotes && (
                        <p className="mt-1 text-[10px] text-amber-400 font-semibold">
                          {t("staleQuotes", { seconds: valuationMutation.data.maxQuoteAgeSeconds })}
                        </p>
                      )}
                    </div>
                  )}
                  {valuationMutation.error && (
                    <p className="mb-2 text-xs text-rose-400">{t("failedValuation")}</p>
                  )}

                  {positionsQuery.isLoading && (
                    <div className="h-20 w-full animate-pulse rounded-xl bg-white/5" />
                  )}
                  {positionsQuery.error && (
                    <p className="text-xs text-rose-400">{t("failedPositions")}</p>
                  )}
                  {positionsQuery.data && positionsQuery.data.length === 0 && (
                    <p className="text-xs text-[var(--mg-text-muted)]">{t("noPositions")}</p>
                  )}
                  {positionsQuery.data && positionsQuery.data.length > 0 && (
                    <div className="overflow-hidden rounded-xl border border-white/10">
                      <table className="min-w-full divide-y divide-white/10">
                        <thead className="bg-white/[0.03]">
                          <tr>
                            <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                              {t("colSymbol")}
                            </th>
                            <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                              {t("colQty")}
                            </th>
                            <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                              {t("colAvgCost")}
                            </th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-white/10 bg-transparent">
                          {positionsQuery.data.map((pos) => (
                            <tr key={pos.symbol} className="hover:bg-white/[0.03] transition-colors">
                              <td className="px-4 py-3 text-xs font-bold text-white">
                                {pos.symbol}
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-white mg-data">
                                {pos.quantity.toLocaleString()}
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                                {pos.avgCost.toLocaleString(undefined, { maximumFractionDigits: 6 })}
                              </td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </div>
              )}

              {selectedOrder && historyQuery.isLoading && (
                <div className="h-24 w-full animate-pulse rounded-xl bg-white/5" />
              )}

              {selectedOrder && historyQuery.error && (
                <p className="text-xs text-rose-400">{t("failedHistory")}</p>
              )}

              {selectedOrder && historyQuery.data && (
                <div className="space-y-3">
                  {historyQuery.data.map((h) => (
                    <div
                      key={h.id}
                      className="p-3 rounded-xl bg-white/5 border border-white/10"
                    >
                      <div className="flex items-center justify-between gap-3">
                        <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {new Date(h.changedAt).toLocaleString()}
                        </span>
                        <span className="mg-badge mg-badge-accent">
                          {h.fromStatus ?? "—"} → {h.toStatus}
                        </span>
                      </div>
                      <div className="mt-2 text-xs text-[var(--mg-text-secondary)]">
                        <span className="font-semibold text-white/90">{h.changedBy}</span>
                        {h.note ? <span className="text-[var(--mg-text-muted)]"> • {h.note}</span> : null}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      )}

      {isCreateOpen && (
        <CreateOrderModal
          isLoading={createMutation.isPending}
          errorMessage={createMutation.error ? t("failedCreate") : null}
          onClose={() => setIsCreateOpen(false)}
          onSubmit={(payload) => createMutation.mutate(payload)}
        />
      )}
    </section>
  );
}

function CreateOrderModal(props: {
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (payload: {
    portfolioId: string;
    side: "Buy" | "Sell";
    symbol: string;
    orderType: "Market" | "Limit";
    quantity: number;
    limitPrice?: number | null;
    notes?: string | null;
  }) => void;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const [portfolioId, setPortfolioId] = React.useState("");
  const [fundId, setFundId] = React.useState<string | null>(null);
  const [side, setSide] = React.useState<"Buy" | "Sell">("Buy");
  const [symbol, setSymbol] = React.useState("");
  const [orderType, setOrderType] = React.useState<"Market" | "Limit">("Market");
  const [quantity, setQuantity] = React.useState<number>(0);
  const [limitPrice, setLimitPrice] = React.useState<number | "">("");
  const [notes, setNotes] = React.useState<string>("");

  const fundsQuery = useFundsSummary();
  const portfoliosQuery = useTradingPortfolios(fundId);

  const canSubmit =
    portfolioId.trim().length > 0 &&
    symbol.trim().length > 0 &&
    quantity > 0 &&
    (orderType === "Market" || limitPrice !== "");

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 bg-black/60" onClick={props.onClose} />
      <div className="relative w-full max-w-lg mg-card border border-white/10 shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-white tracking-tight">{t("modalTitle")}</h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">{t("modalSubtitle")}</p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-white transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            {tc("close")}
          </button>
        </div>

        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelFund")}
              </label>
              <div className="sf-antd-select">
                <Select
                  showSearch
                  placeholder={fundsQuery.isLoading ? t("loadingFunds") : t("selectFund")}
                  value={fundId ?? undefined}
                  onChange={(value) => {
                    setFundId(value);
                    setPortfolioId("");
                  }}
                  optionFilterProp="label"
                  filterOption={(input, option) => {
                    const label = String(option?.label ?? "").toLowerCase();
                    return label.includes(input.toLowerCase());
                  }}
                  options={(fundsQuery.data ?? []).map((f) => ({
                    value: f.fundId,
                    label: `${f.fundId} • ${f.name}`,
                  }))}
                />
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelPortfolio")}
              </label>
              <div className="sf-antd-select">
                <Select
                  showSearch
                  placeholder={!fundId ? t("selectFundFirst") : portfoliosQuery.isLoading ? t("loadingPortfolios") : t("selectPortfolio")}
                  value={portfolioId || undefined}
                  disabled={!fundId}
                  onChange={(value) => setPortfolioId(value)}
                  optionFilterProp="label"
                  notFoundContent={
                    fundId && !portfoliosQuery.isLoading ? (
                      <span className="text-xs text-[var(--mg-text-muted)]">{t("noPortfoliosFund")}</span>
                    ) : null
                  }
                  filterOption={(input, option) => {
                    const label = String(option?.label ?? "").toLowerCase();
                    const search = input.toLowerCase();
                    const extra = String((option as { id?: string } | undefined)?.id ?? "").toLowerCase();
                    return label.includes(search) || extra.includes(search);
                  }}
                  options={(portfoliosQuery.data ?? []).map((p) => ({
                    value: p.portfolioId,
                    label: `${p.fundId} • ${p.name}`,
                    id: p.portfolioId,
                  }))}
                  optionRender={(option) => (
                    <div className="flex items-center justify-between gap-3">
                      <span className="text-xs font-semibold">{option.label}</span>
                      <span className="text-[10px] text-[var(--mg-text-muted)] mg-data">
                        {String((option.data as { id?: string } | undefined)?.id ?? "").slice(0, 8)}
                      </span>
                    </div>
                  )}
                />
              </div>
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("labelSymbol")}
            </label>
            <input
              className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={symbol}
              onChange={(e) => setSymbol(e.target.value)}
              placeholder={t("symbolPlaceholder")}
            />
          </div>

          <div className="grid grid-cols-3 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelSide")}
              </label>
              <select
                className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={side}
                onChange={(e) => setSide(e.target.value as "Buy" | "Sell")}
              >
                <option value="Buy">{t("sideBuy")}</option>
                <option value="Sell">{t("sideSell")}</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelOrderType")}
              </label>
              <select
                className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={orderType}
                onChange={(e) => setOrderType(e.target.value as "Market" | "Limit")}
              >
                <option value="Market">{t("orderTypeMarket")}</option>
                <option value="Limit">{t("orderTypeLimit")}</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelQuantity")}
              </label>
              <input
                type="number"
                className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={Number.isFinite(quantity) ? String(quantity) : ""}
                onChange={(e) => setQuantity(Number(e.target.value))}
                min={0}
              />
            </div>
          </div>

          {orderType === "Limit" && (
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("limitPrice")}
              </label>
              <input
                type="number"
                className="h-10 w-full bg-black/20 border border-white/10 rounded-xl px-4 text-xs text-white focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={limitPrice === "" ? "" : String(limitPrice)}
                onChange={(e) => setLimitPrice(e.target.value === "" ? "" : Number(e.target.value))}
                min={0}
              />
            </div>
          )}

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("notes")}
            </label>
            <textarea
              className="min-h-20 w-full bg-black/20 border border-white/10 rounded-xl px-4 py-3 text-xs text-white placeholder-white/20 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder={t("notesPlaceholder")}
            />
          </div>

          {props.errorMessage && (
            <p className="text-xs text-rose-400 font-medium">{props.errorMessage}</p>
          )}

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              className="mg-button h-10 px-4 text-sm font-bold"
              onClick={props.onClose}
              disabled={props.isLoading}
            >
              {tc("cancel")}
            </button>
            <button
              className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
              disabled={!canSubmit || props.isLoading}
              onClick={() =>
                props.onSubmit({
                  portfolioId,
                  side,
                  symbol,
                  orderType,
                  quantity,
                  limitPrice: orderType === "Limit" ? (limitPrice === "" ? null : limitPrice) : null,
                  notes: notes.trim() ? notes : null,
                })
              }
            >
              {props.isLoading ? t("creating") : t("createDraft")}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}

