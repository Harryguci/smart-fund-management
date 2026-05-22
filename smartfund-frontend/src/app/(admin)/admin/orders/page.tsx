"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Plus,
  Filter,
  History,
  Banknote,
  Clock,
  AlertTriangle,
  XCircle,
  ClipboardList,
  Wallet,
  Briefcase,
  Building,
  CircleDollarSign,
  LineChart,
  Package,
} from "lucide-react";
import { MoneyInput } from "@/components/money-input";
import { usePermissions } from "@/lib/auth/permissions";
import {
  amendTradingOrder,
  approveTradingOrder,
  cancelTradingOrder,
  createTradingOrder,
  getTradingOrderAmendments,
  getTradingOrderCommissions,
  addTradingOrderCommission,
  rejectTradingOrder,
  submitTradingOrder,
  getSettlementBatches,
  cancelExpiredTifOrders,
  getUnsettledOrders,
} from "@/lib/api/admin/trading";
import type {
  TradingOrder,
  TradingOrderStatus,
  AmendmentDto,
  OrderCommissionDto,
  TimeInForce,
  SettlementBatchDto,
  SettlementBatchItemDto,
  AssetClass,
} from "@/lib/api/admin/types";

import {
  useTradingOrderHistory,
  useTradingOrders,
} from "@/features/trading/queries/use-trading-orders";
import {
  useRecordTradingExecutionMutation,
  useTradingExecutions,
} from "@/features/trading/queries/use-trading-executions";
import { useTradingPositions } from "@/features/trading/queries/use-trading-positions";
import { useTradingPortfolioValuationPreviewMutation } from "@/features/trading/queries/use-trading-valuation";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useTradingPortfolios } from "@/features/trading/queries/use-trading-portfolios";
import { listMarketSymbols } from "@/lib/api/market-data";
import { AutoComplete, Select } from "antd";

const STATUS_OPTIONS: TradingOrderStatus[] = [
  "Draft",
  "Submitted",
  "Approved",
  "Rejected",
  "PartiallyExecuted",
  "Completed",
  "Cancelled",
];

const ASSET_CLASS_OPTIONS: AssetClass[] = [
  "Stock",
  "Bond",
  "Cash",
  "ETF",
  "RealEstate",
  "Other",
];

type AdminOrdersT = ReturnType<typeof useTranslations<"AdminOrders">>;

function orderStatusLabel(t: AdminOrdersT, status: string) {
  const key: Record<string, string> = {
    Draft: "statusDraft",
    Submitted: "statusSubmitted",
    Approved: "statusApproved",
    Rejected: "statusRejected",
    PartiallyExecuted: "statusPartiallyExecuted",
    Completed: "statusCompleted",
    Cancelled: "statusCancelled",
  };
  const k = key[status];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : status;
}

function orderSideLabel(t: AdminOrdersT, side: string) {
  if (side === "Buy") return t("sideBuy");
  if (side === "Sell") return t("sideSell");
  return side;
}

function orderTypeLabel(t: AdminOrdersT, orderType: string) {
  const key: Record<string, string> = {
    Market: "orderTypeMarket",
    Limit: "orderTypeLimit",
    Stop: "orderTypeStop",
    StopLimit: "orderTypeStopLimit",
    TrailingStop: "orderTypeTrailingStop",
  };
  const k = key[orderType];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : orderType;
}

function assetClassLabel(t: AdminOrdersT, assetClass: string) {
  const key: Record<string, string> = {
    Stock: "assetClassStock",
    Bond: "assetClassBond",
    Cash: "assetClassCash",
    ETF: "assetClassETF",
    RealEstate: "assetClassRealEstate",
    Other: "assetClassOther",
  };
  const k = key[assetClass];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : assetClass;
}

function tifLabel(t: AdminOrdersT, tif: string | null | undefined) {
  if (!tif) return "—";
  const key: Record<string, string> = {
    Day: "tifDay",
    GTC: "tifGTC",
    IOC: "tifIOC",
    FOK: "tifFOK",
  };
  const k = key[tif];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : tif;
}

function settlementStatusLabel(t: AdminOrdersT, status: string) {
  const key: Record<string, string> = {
    Settled: "settlementSettled",
    Failed: "settlementFailed",
    PartiallySettled: "settlementPartiallySettled",
    Pending: "settlementPending",
  };
  const k = key[status];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : status;
}

function commissionTypeLabel(t: AdminOrdersT, type: string) {
  const key: Record<string, string> = {
    Broker: "commissionBroker",
    Exchange: "commissionExchange",
    Tax: "commissionTax",
    Fee: "commissionFee",
  };
  const k = key[type];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : type;
}

function filterSymbolSuggestions(
  symbols: string[],
  input: string,
  limit = 25,
): string[] {
  const needle = input.trim().toUpperCase();
  if (!needle) return symbols.slice(0, limit);
  const startsWith = symbols.filter((s) => s.startsWith(needle));
  const contains = symbols.filter(
    (s) => !s.startsWith(needle) && s.includes(needle),
  );
  return [...startsWith, ...contains].slice(0, limit);
}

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

function formatTifBadge(tif?: string | null) {
  switch (tif) {
    case "Day":
      return "bg-blue-500/10 text-blue-400 border border-blue-500/20";
    case "GTC":
      return "bg-purple-500/10 text-purple-400 border border-purple-500/20";
    case "IOC":
      return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    case "FOK":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    default:
      return "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]";
  }
}

function getAssetClassIcon(assetClass: AssetClass) {
  switch (assetClass) {
    case "Stock":
      return <Briefcase className="w-3 h-3 text-blue-400" />;
    case "Bond":
      return <Package className="w-3 h-3 text-indigo-400" />;
    case "Cash":
      return <Banknote className="w-3 h-3 text-green-400" />;
    case "ETF":
      return <LineChart className="w-3 h-3 text-teal-400" />;
    case "RealEstate":
      return <Building className="w-3 h-3 text-purple-400" />;
    case "Other":
      return <CircleDollarSign className="w-3 h-3 text-gray-400" />;
    default:
      return null;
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
  const canView =
    hasPermission("SmartFund.Portfolio.Orders.View") ||
    hasPermission("SmartFund.Portfolio.Orders");
  const canSubmit = hasPermission("SmartFund.Portfolio.Orders.Submit");
  const canApprove = hasPermission("SmartFund.Portfolio.Orders.Approve");
  const canReject = hasPermission("SmartFund.Portfolio.Orders.Reject");
  const canCancel = hasPermission("SmartFund.Portfolio.Orders.Cancel");
  const canRecordExecution = hasPermission(
    "SmartFund.Portfolio.Executions.Record",
  );
  const canViewPositions = hasPermission("SmartFund.Portfolio.Positions.View");

  const [status, setStatus] = React.useState<TradingOrderStatus | "">("");
  const [symbol, setSymbol] = React.useState<string>("");
  const [portfolioId, setPortfolioId] = React.useState<string>("");
  const [selectedOrder, setSelectedOrder] = React.useState<TradingOrder | null>(
    null,
  );
  const [isCreateOpen, setIsCreateOpen] = React.useState(false);
  const [isAmendOpen, setIsAmendOpen] = React.useState(false);
  const [isAddCommissionOpen, setIsAddCommissionOpen] = React.useState(false);
  const [detailTab, setDetailTab] = React.useState<
    "details" | "amendments" | "commissions"
  >("details");
  const [showSettlements, setShowSettlements] = React.useState(false);
  const [showUnsettled, setShowUnsettled] = React.useState(false);

  const ordersQuery = useTradingOrders({
    status: status || undefined,
    symbol: symbol || undefined,
    portfolioId: portfolioId || undefined,
    page: 1,
    pageSize: 100,
  });

  const historyQuery = useTradingOrderHistory(selectedOrder?.orderId ?? null);
  const executionsQuery = useTradingExecutions(selectedOrder?.orderId ?? null);
  const recordExecutionMutation = useRecordTradingExecutionMutation(
    selectedOrder?.orderId ?? null,
  );
  const positionsQuery = useTradingPositions(
    selectedOrder && canViewPositions ? selectedOrder.portfolioId : null,
  );
  const valuationMutation = useTradingPortfolioValuationPreviewMutation(
    selectedOrder && canViewPositions ? selectedOrder.portfolioId : null,
  );

  // Phase 4 queries
  const amendmentsQuery = useQuery({
    queryKey: [
      "admin",
      "trading",
      "orders",
      selectedOrder?.orderId,
      "amendments",
    ],
    queryFn: () =>
      getTradingOrderAmendments(accessToken ?? "", selectedOrder!.orderId),
    enabled: !!selectedOrder && !!accessToken && detailTab === "amendments",
  });

  const commissionsQuery = useQuery({
    queryKey: [
      "admin",
      "trading",
      "orders",
      selectedOrder?.orderId,
      "commissions",
    ],
    queryFn: () =>
      getTradingOrderCommissions(accessToken ?? "", selectedOrder!.orderId),
    enabled: !!selectedOrder && !!accessToken && detailTab === "commissions",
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

  type CreatePayload = {
    portfolioId: string;
    side: "Buy" | "Sell";
    symbol: string;
    orderType: "Market" | "Limit" | "Stop" | "StopLimit" | "TrailingStop";
    quantity: number;
    limitPrice?: number | null;
    notes?: string | null;
    timeInForce?: string | null;
    stopPrice?: number | null;
    trailingStopPercent?: number | null;
    settlementDate?: string | null;
  };

  const createMutation = useMutation({
    mutationFn: async (payload: CreatePayload) =>
      createTradingOrder(accessToken ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      setIsCreateOpen(false);
    },
  });

  const transitionMutation = useMutation({
    mutationFn: async (action: {
      type: "submit" | "approve" | "reject" | "cancel";
      orderId: string;
      reason?: string | null;
    }) => {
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
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", updated.orderId, "history"],
      });
      setSelectedOrder(updated);
    },
  });

  const amendMutation = useMutation({
    mutationFn: async (payload: {
      orderId: string;
      data: Parameters<typeof amendTradingOrder>[2];
    }) => amendTradingOrder(accessToken ?? "", payload.orderId, payload.data),
    onSuccess: (updated) => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", updated.orderId, "amendments"],
      });
      setSelectedOrder(updated);
      setIsAmendOpen(false);
    },
  });

  const addCommissionMutation = useMutation({
    mutationFn: async (payload: {
      orderId: string;
      data: Parameters<typeof addTradingOrderCommission>[2];
    }) =>
      addTradingOrderCommission(
        accessToken ?? "",
        payload.orderId,
        payload.data,
      ),
    onSuccess: () => {
      if (selectedOrder) {
        queryClient.invalidateQueries({
          queryKey: [
            "admin",
            "trading",
            "orders",
            selectedOrder.orderId,
            "commissions",
          ],
        });
      }
      setIsAddCommissionOpen(false);
    },
  });

  const cancelExpiredTifMutation = useMutation({
    mutationFn: () => cancelExpiredTifOrders(accessToken ?? ""),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
    },
  });

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="mg-heading-lg tracking-tight">
              {t("title")}
            </h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              {t("subtitle")}
            </p>
          </div>
          <div className="flex items-center gap-2">
            {canCreate && (
              <button
                onClick={() => setIsCreateOpen(true)}
                className="mg-button mg-button-primary h-10 px-4 text-sm font-bold inline-flex items-center gap-2"
              >
                <Plus className="w-4 h-4" />
                {t("newOrder")}
              </button>
            )}
            <button
              onClick={() => setShowSettlements(!showSettlements)}
              className={`mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 ${showSettlements ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]" : ""}`}
            >
              <Wallet className="w-4 h-4" />
              {t("settlements")}
            </button>
            <button
              onClick={() => {
                showUnsettled
                  ? setShowUnsettled(false)
                  : setShowUnsettled(true);
              }}
              className={`mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 ${showUnsettled ? "bg-amber-500/20 text-amber-400" : ""}`}
            >
              <AlertTriangle className="w-4 h-4" />
              {t("unsettledOrders")}
            </button>
            <button
              className="mg-button h-10 px-4 text-sm font-bold inline-flex items-center gap-2 disabled:opacity-50"
              disabled={cancelExpiredTifMutation.isPending}
              onClick={() => {
                if (
                  window.confirm(
                    t("confirmCancelExpired"),
                  )
                ) {
                  cancelExpiredTifMutation.mutate();
                }
              }}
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

      {/* Settlement Batches Panel */}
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
          {settlementBatchesQuery.data &&
            settlementBatchesQuery.data.length === 0 && (
              <p className="text-xs text-[var(--mg-text-muted)]">
                {t("noSettlementBatches")}
              </p>
            )}
          {settlementBatchesQuery.data &&
            settlementBatchesQuery.data.length > 0 && (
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
                      .slice(0, 10)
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
                            {new Date(
                              batch.settlementDate,
                            ).toLocaleDateString()}
                          </td>
                          <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                            {batch.totalSettlementAmount.toLocaleString(
                              undefined,
                              { minimumFractionDigits: 2 },
                            )}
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

      {/* Unsettled Orders Panel */}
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
            <p className="text-xs text-rose-400">
              {t("failedUnsettledOrders")}
            </p>
          )}
          {unsettledOrdersQuery.data &&
            unsettledOrdersQuery.data.length === 0 && (
              <p className="text-xs text-[var(--mg-text-muted)]">
                {t("noUnsettledOrders")}
              </p>
            )}
          {unsettledOrdersQuery.data &&
            unsettledOrdersQuery.data.length > 0 && (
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
                    {unsettledOrdersQuery.data.map((order: TradingOrder) => (
                      <tr
                        key={order.orderId}
                        className="hover:bg-[var(--mg-surface-hover)] transition-colors cursor-pointer"
                        onClick={() => {
                          setSelectedOrder(order);
                          setShowUnsettled(false);
                        }}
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
                            ? new Date(
                                order.settlementDate,
                              ).toLocaleDateString()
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
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_480px]">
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
                  {ordersQuery.data?.map((order) => {
                    const isSelected = selectedOrder?.orderId === order.orderId;
                    return (
                      <tr
                        key={order.orderId}
                        className={`transition-all duration-200 cursor-pointer group ${
                          isSelected
                            ? "bg-[var(--mg-accent-start)]/10"
                            : "hover:bg-[var(--mg-surface-hover)]"
                        }`}
                        onClick={() => setSelectedOrder(order)}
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
                          {order.orderType === "Limit" &&
                            order.limitPrice != null && (
                              <div className="text-[10px] text-[var(--mg-text-muted)] font-semibold mt-1 mg-data">
                                @ {order.limitPrice.toLocaleString()}
                              </div>
                            )}
                          {(order.orderType === "Stop" ||
                            order.orderType === "StopLimit") &&
                            order.stopPrice != null && (
                              <div className="text-[10px] text-[var(--mg-text-muted)] font-semibold mt-1 mg-data">
                                {t("labelStop")}{" "}
                                {order.stopPrice.toLocaleString()}
                              </div>
                            )}
                          {order.orderType === "TrailingStop" &&
                            order.trailingStopPercent != null && (
                              <div className="text-[10px] text-[var(--mg-text-muted)] font-semibold mt-1 mg-data">
                                {t("labelTrail")} {order.trailingStopPercent}%
                              </div>
                            )}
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
                  <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                    {selectedOrder ? t("orderDetail") : t("orderHistory")}
                  </h3>
                </div>
                {selectedOrder && (
                  <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    {selectedOrder.symbol}
                  </span>
                )}
              </div>

              {/* Tab Bar for Detail Panel */}
              {selectedOrder && (
                <div className="flex gap-1 mb-4 border-b border-[var(--mg-border-ghost)] pb-2">
                  {(["details", "amendments", "commissions"] as const).map(
                    (tab) => (
                      <button
                        key={tab}
                        onClick={() => setDetailTab(tab)}
                        className={`px-3 py-1.5 text-[10px] font-bold uppercase tracking-widest rounded-lg transition-all ${
                          detailTab === tab
                            ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]"
                            : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
                        }`}
                      >
                        {tab === "details"
                          ? t("details")
                          : tab === "amendments"
                            ? t("amendments")
                            : t("commissions")}
                      </button>
                    ),
                  )}
                </div>
              )}

              {/* ── DETAILS TAB ── */}
              {selectedOrder && detailTab === "details" && (
                <div className="mb-4 p-4 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] space-y-3">
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("portfolio")}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data break-all">
                        {selectedOrder.portfolioId}
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("created")}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
                        {new Date(selectedOrder.createdAt).toLocaleString()}
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                        {t("createdBy", { name: selectedOrder.createdBy })}
                      </p>
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("order")}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                        <span className="font-bold">
                          {orderSideLabel(t, selectedOrder.side)}
                        </span>{" "}
                        <span className="mg-data">
                          {selectedOrder.quantity.toLocaleString()}
                        </span>{" "}
                        <span className="font-bold">
                          {selectedOrder.symbol}
                        </span>
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                        {orderTypeLabel(t, selectedOrder.orderType)}
                        {selectedOrder.orderType === "Limit" &&
                        selectedOrder.limitPrice != null
                          ? ` @ ${selectedOrder.limitPrice.toLocaleString()}`
                          : ""}
                        {(selectedOrder.orderType === "Stop" ||
                          selectedOrder.orderType === "StopLimit") &&
                        selectedOrder.stopPrice != null
                          ? ` | ${t("labelStop")} ${selectedOrder.stopPrice.toLocaleString()}`
                          : ""}
                        {selectedOrder.orderType === "TrailingStop" &&
                        selectedOrder.trailingStopPercent != null
                          ? ` | ${t("labelTrail")} ${selectedOrder.trailingStopPercent}%`
                          : ""}
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("executed")}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
                        {selectedOrder.executedQuantity.toLocaleString()}
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1 mg-data">
                        {tc("notional")}{" "}
                        {selectedOrder.executedNotional.toLocaleString()}
                      </p>
                    </div>
                  </div>

                  {/* Phase 4: TIF, Settlement, Stop info */}
                  <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("timeInForce")}
                      </p>
                      <p className="mt-1">
                        <span
                          className={`mg-badge text-[10px] ${formatTifBadge(selectedOrder.timeInForce)}`}
                        >
                          {selectedOrder.timeInForce
                            ? tifLabel(t, selectedOrder.timeInForce)
                            : "—"}
                        </span>
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("settlementDate")}
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                        {selectedOrder.settlementDate
                          ? new Date(
                              selectedOrder.settlementDate,
                            ).toLocaleDateString()
                          : "—"}
                      </p>
                    </div>
                  </div>

                  {(selectedOrder.orderType === "Stop" ||
                    selectedOrder.orderType === "StopLimit" ||
                    selectedOrder.orderType === "TrailingStop") && (
                    <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
                      <div>
                        <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {t("stopStatus")}
                        </p>
                        <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                          {selectedOrder.stopTriggered ? (
                            <span className="text-[var(--mg-success)] font-bold">
                              {t("triggered")}
                              {selectedOrder.stopTriggeredAt
                                ? ` • ${new Date(selectedOrder.stopTriggeredAt).toLocaleString()}`
                                : ""}
                            </span>
                          ) : (
                            <span className="text-[var(--mg-text-muted)]">
                              {t("notTriggered")}
                            </span>
                          )}
                        </p>
                      </div>
                      <div className="text-right">
                        <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {t("commission")}
                        </p>
                        <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
                          {selectedOrder.commissionAmount != null
                            ? `${selectedOrder.commissionAmount.toLocaleString()} ${selectedOrder.commissionCurrency ?? ""}`
                            : "—"}
                        </p>
                      </div>
                    </div>
                  )}

                  {selectedOrder.notes && (
                    <div className="pt-2 border-t border-[var(--mg-border)]">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] mb-1">
                        {t("notes")}
                      </p>
                      <p className="text-xs text-[var(--mg-text-secondary)]">
                        {selectedOrder.notes}
                      </p>
                    </div>
                  )}

                  <div className="flex items-center justify-between pt-2 border-t border-[var(--mg-border)]">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      {t("actions")}
                    </span>
                    <span
                      className={`mg-badge ${formatStatusBadge(selectedOrder.status)}`}
                    >
                      {orderStatusLabel(t, selectedOrder.status)}
                    </span>
                  </div>

                  <div className="grid grid-cols-2 gap-2">
                    <button
                      className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canSubmit && selectedOrder.status === "Draft")
                      }
                      onClick={() =>
                        transitionMutation.mutate({
                          type: "submit",
                          orderId: selectedOrder.orderId,
                        })
                      }
                    >
                      {t("submit")}
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canApprove && selectedOrder.status === "Submitted")
                      }
                      onClick={() =>
                        transitionMutation.mutate({
                          type: "approve",
                          orderId: selectedOrder.orderId,
                        })
                      }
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
                        transitionMutation.mutate({
                          type: "reject",
                          orderId: selectedOrder.orderId,
                          reason,
                        });
                      }}
                    >
                      {t("reject")}
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold text-rose-300 hover:text-[var(--mg-danger)] hover:bg-rose-500/10 disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(
                          canCancel &&
                          ["Draft", "Submitted", "Approved"].includes(
                            selectedOrder.status,
                          )
                        )
                      }
                      onClick={() => {
                        const reason = window.prompt(t("promptCancel")) ?? "";
                        transitionMutation.mutate({
                          type: "cancel",
                          orderId: selectedOrder.orderId,
                          reason,
                        });
                      }}
                    >
                      {t("cancel")}
                    </button>
                  </div>

                  {/* Phase 4: Amend Button */}
                  <div className="grid grid-cols-2 gap-2">
                    <button
                      className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        !["Draft", "Submitted", "Approved"].includes(
                          selectedOrder.status,
                        )
                      }
                      onClick={() => setIsAmendOpen(true)}
                    >
                      {t("amendOrder")}
                    </button>
                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        ![
                          "Approved",
                          "PartiallyExecuted",
                          "Completed",
                        ].includes(selectedOrder.status)
                      }
                      onClick={() => setIsAddCommissionOpen(true)}
                    >
                      {t("addCommission")}
                    </button>
                  </div>

                  {transitionMutation.error && (
                    <p className="text-xs text-rose-400 font-medium">
                      {t("actionFailed")}
                    </p>
                  )}
                </div>
              )}

              {/* ── AMENDMENTS TAB ── */}
              {selectedOrder && detailTab === "amendments" && (
                <div className="mb-4 space-y-3">
                  {amendmentsQuery.isLoading && (
                    <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
                  )}
                  {amendmentsQuery.error && (
                    <p className="text-xs text-rose-400">
                      {t("failedAmendments")}
                    </p>
                  )}
                  {amendmentsQuery.data &&
                    amendmentsQuery.data.length === 0 && (
                      <p className="text-xs text-[var(--mg-text-muted)]">
                        {t("noAmendments")}
                      </p>
                    )}
                  {amendmentsQuery.data && amendmentsQuery.data.length > 0 && (
                    <div className="space-y-2">
                      {amendmentsQuery.data.map((amendment: AmendmentDto) => (
                        <div
                          key={amendment.amendmentId}
                          className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
                        >
                          <div className="flex items-center justify-between">
                            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                              {amendment.amendmentType}
                            </span>
                            <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                              {new Date(amendment.changedAt).toLocaleString()}
                            </span>
                          </div>
                          <div className="mt-2 grid grid-cols-2 gap-2 text-[11px]">
                            {amendment.oldQuantity != null && (
                              <>
                                <span className="text-rose-400 line-through">
                                  {amendment.oldQuantity}
                                </span>
                                <span className="text-[var(--mg-success)]">
                                  {amendment.newQuantity}
                                </span>
                              </>
                            )}
                            {amendment.oldLimitPrice != null && (
                              <>
                                <span className="text-rose-400 line-through">
                                  @{amendment.oldLimitPrice}
                                </span>
                                <span className="text-[var(--mg-success)]">
                                  @{amendment.newLimitPrice}
                                </span>
                              </>
                            )}
                            {amendment.oldStopPrice != null && (
                              <>
                                <span className="text-rose-400 line-through">
                                  {t("labelStop")} {amendment.oldStopPrice}
                                </span>
                                <span className="text-[var(--mg-success)]">
                                  {t("labelStop")} {amendment.newStopPrice}
                                </span>
                              </>
                            )}
                            {amendment.oldTimeInForce != null && (
                              <>
                                <span className="text-rose-400 line-through">
                                  {tifLabel(t, amendment.oldTimeInForce)}
                                </span>
                                <span className="text-[var(--mg-success)]">
                                  {tifLabel(t, amendment.newTimeInForce)}
                                </span>
                              </>
                            )}
                            {amendment.oldTrailingStopPercent != null && (
                              <>
                                <span className="text-rose-400 line-through">
                                  {t("labelTrail")}{" "}
                                  {amendment.oldTrailingStopPercent}%
                                </span>
                                <span className="text-[var(--mg-success)]">
                                  {t("labelTrail")}{" "}
                                  {amendment.newTrailingStopPercent}%
                                </span>
                              </>
                            )}
                          </div>
                          {amendment.reason && (
                            <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                              {t("reason")}: {amendment.reason}
                            </div>
                          )}
                          <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                            {t("changedBy")}:{" "}
                            {amendment.changedBy}
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              )}

              {/* ── COMMISSIONS TAB ── */}
              {selectedOrder && detailTab === "commissions" && (
                <div className="mb-4 space-y-3">
                  <div className="flex items-center justify-between">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      {t("orderCommissions")}
                    </span>
                    <button
                      className="mg-button mg-button-primary h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                      disabled={
                        ![
                          "Approved",
                          "PartiallyExecuted",
                          "Completed",
                        ].includes(selectedOrder.status)
                      }
                      onClick={() => setIsAddCommissionOpen(true)}
                    >
                      {t("addCommission")}
                    </button>
                  </div>

                  {commissionsQuery.isLoading && (
                    <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
                  )}
                  {commissionsQuery.error && (
                    <p className="text-xs text-rose-400">
                      {t("failedCommissions")}
                    </p>
                  )}
                  {commissionsQuery.data &&
                    commissionsQuery.data.length === 0 && (
                      <p className="text-xs text-[var(--mg-text-muted)]">
                        {t("noCommissions")}
                      </p>
                    )}
                  {commissionsQuery.data &&
                    commissionsQuery.data.length > 0 && (
                      <div className="space-y-2">
                        {commissionsQuery.data.map(
                          (commission: OrderCommissionDto) => (
                            <div
                              key={commission.commissionId}
                              className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
                            >
                              <div className="flex items-center justify-between">
                                <span className="mg-badge mg-badge-accent text-[10px]">
                                  {commissionTypeLabel(
                                    t,
                                    commission.commissionType,
                                  )}
                                </span>
                                <span className="text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                                  {commission.amount.toLocaleString(undefined, {
                                    minimumFractionDigits: 2,
                                  })}
                                  <span className="text-[var(--mg-text-muted)] ml-1">
                                    {commission.currency}
                                  </span>
                                </span>
                              </div>
                              {commission.description && (
                                <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                  {commission.description}
                                </div>
                              )}
                              <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
                                {new Date(
                                  commission.createdAt,
                                ).toLocaleString()}
                              </div>
                            </div>
                          ),
                        )}
                      </div>
                    )}
                </div>
              )}

              {!selectedOrder && (
                <p className="text-xs text-[var(--mg-text-muted)]">
                  {t("selectOrderHint")}
                </p>
              )}

              {/* Executions - shown when in details tab */}
              {selectedOrder && detailTab === "details" && (
                <div className="mb-5">
                  <div className="flex items-center justify-between mb-2">
                    <div className="flex items-center gap-2">
                      <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        {t("executions")}
                      </span>
                      <span className="mg-badge text-[10px] bg-[var(--mg-accent-start)]/10 text-[var(--mg-accent-start)] border border-[var(--mg-accent-start)]/20">
                        {t("remaining")}:{" "}
                        {(
                          selectedOrder.quantity -
                          selectedOrder.executedQuantity
                        ).toLocaleString()}
                      </span>
                    </div>
                    {canRecordExecution &&
                      ["Approved", "PartiallyExecuted"].includes(
                        selectedOrder.status,
                      ) && (
                        <button
                          className="mg-button mg-button-primary h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                          disabled={recordExecutionMutation.isPending}
                          onClick={() => {
                            const remainingQty =
                              selectedOrder.quantity -
                              selectedOrder.executedQuantity;
                            const qtyRaw =
                              window.prompt(
                                `${t("promptQty")}\n${t("remaining")}: ${remainingQty.toLocaleString()}`,
                              ) ?? "";
                            const priceRaw =
                              window.prompt(t("promptPrice")) ?? "";
                            const executedQty = Number(qtyRaw);
                            const executedPrice = Number(priceRaw);
                            if (
                              !Number.isFinite(executedQty) ||
                              executedQty <= 0
                            )
                              return;
                            if (
                              !Number.isFinite(executedPrice) ||
                              executedPrice <= 0
                            )
                              return;
                            if (executedQty > remainingQty) {
                              window.alert(
                                `${t("qtyExceedsRemaining")}. ${t("remaining")}: ${remainingQty.toLocaleString()}, ${t("enteredQty")}: ${executedQty.toLocaleString()}`,
                              );
                              return;
                            }
                            const executionPayload = {
                              executedQty,
                              executedPrice,
                              executedAt: new Date().toISOString(),
                              venue: null,
                            } as const;
                            recordExecutionMutation.mutate({
                              ...executionPayload,
                            });
                          }}
                        >
                          {t("recordExecution")}
                        </button>
                      )}
                  </div>

                  {executionsQuery.isLoading && (
                    <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
                  )}
                  {executionsQuery.error && (
                    <p className="text-xs text-rose-400">
                      {t("failedExecutions")}
                    </p>
                  )}
                  {executionsQuery.data &&
                    executionsQuery.data.length === 0 && (
                      <p className="text-xs text-[var(--mg-text-muted)]">
                        {t("noExecutions")}
                      </p>
                    )}
                  {executionsQuery.data && executionsQuery.data.length > 0 && (
                    <div className="space-y-2">
                      {executionsQuery.data.map((ex) => (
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
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                  {recordExecutionMutation.error && (
                    <p className="mt-2 text-xs text-rose-400">
                      {recordExecutionMutation.error instanceof Error
                        ? recordExecutionMutation.error.message
                        : t("failedRecordExecution")}
                    </p>
                  )}
                </div>
              )}

              {selectedOrder && canViewPositions && detailTab === "details" && (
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
                    <div className="mb-3 p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]">
                      <div className="flex items-center justify-between">
                        <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {t("totalValueAsOf", {
                            time: new Date(
                              valuationMutation.data.asOf,
                            ).toLocaleTimeString(),
                          })}
                        </span>
                        <span className="text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                          {valuationMutation.data.totalValue.toLocaleString(
                            undefined,
                            {
                              style: "currency",
                              currency: valuationMutation.data.currency,
                              maximumFractionDigits: 0,
                            },
                          )}
                        </span>
                      </div>
                      {valuationMutation.data.usedStaleQuotes && (
                        <p className="mt-1 text-[10px] text-amber-400 font-semibold">
                          {t("staleQuotes", {
                            seconds: valuationMutation.data.maxQuoteAgeSeconds,
                          })}
                        </p>
                      )}
                    </div>
                  )}
                  {valuationMutation.error && (
                    <p className="mb-2 text-xs text-rose-400">
                      {t("failedValuation")}
                    </p>
                  )}

                  {positionsQuery.isLoading && (
                    <div className="h-20 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
                  )}
                  {positionsQuery.error && (
                    <p className="text-xs text-rose-400">
                      {t("failedPositions")}
                    </p>
                  )}
                  {positionsQuery.data && positionsQuery.data.length === 0 && (
                    <p className="text-xs text-[var(--mg-text-muted)]">
                      {t("noPositions")}
                    </p>
                  )}
                  {positionsQuery.data && positionsQuery.data.length > 0 && (
                    <div className="overflow-hidden rounded-xl border border-[var(--mg-border)]">
                      <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                        <thead className="bg-[var(--mg-surface-hover)]">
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
                        <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                          {positionsQuery.data.map((pos) => (
                            <tr
                              key={pos.symbol}
                              className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                            >
                              <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-primary)]">
                                <div className="flex items-center gap-1.5">
                                  {getAssetClassIcon(pos.assetClass)}
                                  {pos.symbol}
                                </div>
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                                {pos.quantity.toLocaleString()}
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                                {pos.avgCost.toLocaleString(undefined, {
                                  maximumFractionDigits: 6,
                                })}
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
                <div className="h-24 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
              )}

              {selectedOrder && historyQuery.error && (
                <p className="text-xs text-rose-400">{t("failedHistory")}</p>
              )}

              {selectedOrder && historyQuery.data && (
                <div className="space-y-3">
                  {historyQuery.data.map((h) => (
                    <div
                      key={h.id}
                      className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
                    >
                      <div className="flex items-center justify-between gap-3">
                        <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          {new Date(h.changedAt).toLocaleString()}
                        </span>
                        <span className="mg-badge mg-badge-accent">
                          {h.fromStatus
                            ? orderStatusLabel(t, h.fromStatus)
                            : "—"}{" "}
                          → {orderStatusLabel(t, h.toStatus)}
                        </span>
                      </div>
                      <div className="mt-2 text-xs text-[var(--mg-text-secondary)]">
                        <span className="font-semibold text-[var(--mg-text-secondary)]">
                          {h.changedBy}
                        </span>
                        {h.note ? (
                          <span className="text-[var(--mg-text-muted)]">
                            {" "}
                            • {h.note}
                          </span>
                        ) : null}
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

      {isAmendOpen && selectedOrder && (
        <AmendOrderModal
          order={selectedOrder}
          isLoading={amendMutation.isPending}
          errorMessage={
            amendMutation.error
              ? t("failedAmend")
              : null
          }
          onClose={() => setIsAmendOpen(false)}
          onSubmit={(data) =>
            amendMutation.mutate({ orderId: selectedOrder.orderId, data })
          }
        />
      )}

      {isAddCommissionOpen && selectedOrder && (
        <AddCommissionModal
          orderId={selectedOrder.orderId}
          isLoading={addCommissionMutation.isPending}
          errorMessage={
            addCommissionMutation.error
              ? t("failedAddCommission")
              : null
          }
          onClose={() => setIsAddCommissionOpen(false)}
          onSubmit={(data) =>
            addCommissionMutation.mutate({
              orderId: selectedOrder.orderId,
              data,
            })
          }
        />
      )}
    </section>
  );
}

type CreatePayload = {
  portfolioId: string;
  side: "Buy" | "Sell";
  symbol: string;
  assetClass: AssetClass;
  orderType: "Market" | "Limit" | "Stop" | "StopLimit" | "TrailingStop";
  quantity: number;
  limitPrice?: number | null;
  notes?: string | null;
  timeInForce?: string | null;
  stopPrice?: number | null;
  trailingStopPercent?: number | null;
  settlementDate?: string | null;
};

function CreateOrderModal(props: {
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (payload: CreatePayload) => void;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const [fundId, setFundId] = React.useState<string | null>(null);
  const [side, setSide] = React.useState<"Buy" | "Sell">("Buy");
  const [symbol, setSymbol] = React.useState("");
  const [assetClass, setAssetClass] = React.useState<AssetClass>("Stock");
  const [orderType, setOrderType] = React.useState<
    "Market" | "Limit" | "Stop" | "StopLimit" | "TrailingStop"
  >("Market");
  const [quantity, setQuantity] = React.useState<number>(0);
  const [limitPrice, setLimitPrice] = React.useState<number | "">("");
  const [stopPrice, setStopPrice] = React.useState<number | "">("");
  const [trailingStopPercent, setTrailingStopPercent] = React.useState<
    number | ""
  >("");
  const [timeInForce, setTimeInForce] = React.useState<string>("Day");
  const [settlementDate, setSettlementDate] = React.useState<string>("");
  const [notes, setNotes] = React.useState<string>("");

  const fundsQuery = useFundsSummary();
  const portfoliosQuery = useTradingPortfolios(fundId);

  const portfolioCount = portfoliosQuery.data?.length ?? 0;
  const hasExactlyOnePortfolio = portfolioCount === 1;
  // 1 Fund = exactly 1 Portfolio — only auto-select when the invariant is met.
  const selectedPortfolioId = hasExactlyOnePortfolio
    ? (portfoliosQuery.data?.[0]?.portfolioId ?? "")
    : "";

  const positionsQuery = useTradingPositions(
    selectedPortfolioId ? selectedPortfolioId : null,
  );
  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "order-create"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 60_000,
  });

  const sellablePositions = React.useMemo(
    () =>
      (positionsQuery.data ?? []).filter(
        (p) => p.quantity > 0 && p.symbol.trim().length > 0,
      ),
    [positionsQuery.data],
  );

  const tradableSymbols = React.useMemo(() => {
    const fromRegistry = (symbolsInventoryQuery.data ?? [])
      .filter((s) => s.isActive)
      .map((s) => s.symbol.trim().toUpperCase())
      .filter(Boolean);
    if (fromRegistry.length > 0) {
      return [...new Set(fromRegistry)].sort();
    }
    return [...new Set(sellablePositions.map((p) => p.symbol.toUpperCase()))].sort();
  }, [symbolsInventoryQuery.data, sellablePositions]);

  const symbolAutocompleteOptions = React.useMemo(
    () =>
      filterSymbolSuggestions(tradableSymbols, symbol).map((s) => ({
        value: s,
      })),
    [tradableSymbols, symbol],
  );

  const selectedHolding = React.useMemo(
    () =>
      sellablePositions.find(
        (p) => p.symbol.toUpperCase() === symbol.trim().toUpperCase(),
      ) ?? null,
    [sellablePositions, symbol],
  );

  React.useEffect(() => {
    setSymbol("");
    setQuantity(0);
  }, [side, selectedPortfolioId]);

  const needsLimitPrice = orderType === "Limit" || orderType === "StopLimit";
  const needsStopPrice =
    orderType === "Stop" ||
    orderType === "StopLimit" ||
    orderType === "TrailingStop";
  const needsTrailingPercent = orderType === "TrailingStop";

  const sellQtyValid =
    side !== "Sell" ||
    !selectedHolding ||
    (quantity > 0 && quantity <= selectedHolding.quantity);

  const canSubmit =
    selectedPortfolioId.length > 0 &&
    symbol.trim().length > 0 &&
    quantity > 0 &&
    sellQtyValid &&
    (side !== "Sell" || sellablePositions.length > 0) &&
    (!needsLimitPrice || limitPrice !== "") &&
    (!needsStopPrice || stopPrice !== "") &&
    (!needsTrailingPercent || trailingStopPercent !== "");

  const portfolioConstraintMessage =
    !fundId || portfoliosQuery.isLoading
      ? null
      : portfoliosQuery.error
        ? t("failedPortfoliosFund")
        : portfolioCount === 0
          ? t("noPortfoliosFund")
          : portfolioCount > 1
            ? t("multiplePortfoliosFund")
            : null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-xl mg-card border border-[var(--mg-border)] shadow-2xl max-h-[90vh] overflow-y-auto">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              {t("modalTitle")}
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              {t("modalSubtitle")}
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            {tc("close")}
          </button>
        </div>

        <div className="space-y-4">
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div className="space-y-1.5 min-w-0">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelFund")}
              </label>
              <div className="sf-antd-select min-w-0">
                <Select
                  className="w-full"
                  showSearch
                  placeholder={
                    fundsQuery.isLoading ? t("loadingFunds") : t("selectFund")
                  }
                  notFoundContent={t("selectNotFound")}
                  value={fundId ?? undefined}
                  onChange={setFundId}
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

            {/* Portfolio is auto-selected — 1 Fund = exactly 1 Portfolio */}
            <div className="space-y-1.5 min-w-0">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelPortfolio")}
              </label>
              <div className="h-10 flex items-center gap-2 w-full min-w-0 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4">
                {fundId && portfoliosQuery.isLoading ? (
                  <div className="w-4 h-4 rounded-full border-2 border-[var(--mg-border-strong)] border-t-white animate-spin" />
                ) : fundId && portfoliosQuery.error ? (
                  <span className="text-xs text-rose-400 truncate">
                    {t("failedPortfoliosFund")}
                  </span>
                ) : selectedPortfolioId ? (
                  <>
                    <span className="text-xs text-[var(--mg-text-primary)] font-bold shrink-0">
                      {selectedPortfolioId.slice(0, 8)}
                    </span>
                    <span className="text-[10px] text-[var(--mg-text-muted)] truncate">
                      {t("autoSelected")}
                    </span>
                  </>
                ) : (
                  <span className="text-xs text-[var(--mg-text-muted)] truncate">
                    {fundId ? t("noPortfoliosFund") : t("selectFundFirst")}
                  </span>
                )}
              </div>
              {portfolioConstraintMessage && (
                <p
                  className={`text-[10px] mt-1 ${
                    portfoliosQuery.error || portfolioCount > 1
                      ? "text-rose-400"
                      : "text-amber-400"
                  }`}
                >
                  {portfolioConstraintMessage}
                </p>
              )}
            </div>
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {side === "Sell" ? t("labelSymbolSell") : t("labelSymbolBuy")}
              </label>
              {!selectedPortfolioId ? (
                <div className="h-10 flex items-center px-4 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] text-xs text-[var(--mg-text-muted)]">
                  {t("selectFundFirst")}
                </div>
              ) : side === "Sell" ? (
                <div className="sf-antd-select min-w-0">
                  <Select
                    className="w-full"
                    showSearch
                    placeholder={
                      positionsQuery.isLoading
                        ? t("loadingHoldings")
                        : t("selectHolding")
                    }
                    notFoundContent={t("selectNotFound")}
                    value={symbol || undefined}
                    disabled={positionsQuery.isLoading}
                    onChange={(value) => {
                      const next = String(value);
                      setSymbol(next);
                      const pos = sellablePositions.find(
                        (p) => p.symbol === next,
                      );
                      if (pos) {
                        setAssetClass(pos.assetClass);
                        if (quantity > pos.quantity) {
                          setQuantity(pos.quantity);
                        }
                      }
                    }}
                    optionFilterProp="label"
                    filterOption={(input, option) => {
                      const label = String(option?.label ?? "").toLowerCase();
                      return label.includes(input.toLowerCase());
                    }}
                    options={sellablePositions.map((p) => ({
                      value: p.symbol,
                      label: `${p.symbol} · ${p.quantity.toLocaleString()} · ${assetClassLabel(t, p.assetClass)}`,
                    }))}
                  />
                </div>
              ) : (
                <div className="sf-antd-select min-w-0">
                  <AutoComplete
                    className="w-full"
                    value={symbol}
                    options={symbolAutocompleteOptions}
                    onChange={(value) => setSymbol(value.toUpperCase())}
                    onSelect={(value) => setSymbol(String(value).toUpperCase())}
                    placeholder={t("symbolSearchPlaceholder")}
                    notFoundContent={
                      symbolsInventoryQuery.isLoading
                        ? t("loadingSymbols")
                        : t("selectNotFound")
                    }
                    filterOption={false}
                  />
                </div>
              )}
              {side === "Sell" && selectedPortfolioId && !positionsQuery.isLoading && (
                sellablePositions.length === 0 ? (
                  <p className="text-[10px] text-amber-400">{t("noHoldings")}</p>
                ) : selectedHolding ? (
                  <p className="text-[10px] text-[var(--mg-text-muted)]">
                    {t("availableQty")}:{" "}
                    <span className="font-bold text-[var(--mg-text-secondary)]">
                      {selectedHolding.quantity.toLocaleString()}
                    </span>
                  </p>
                ) : null
              )}
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("assetClass")}
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all disabled:opacity-60"
                value={assetClass}
                disabled={side === "Sell" && Boolean(selectedHolding)}
                onChange={(e) => setAssetClass(e.target.value as AssetClass)}
              >
                {ASSET_CLASS_OPTIONS.map((ac) => (
                  <option key={ac} value={ac}>
                    {assetClassLabel(t, ac)}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="grid grid-cols-3 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelSide")}
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={side}
                onChange={(e) => {
                  setSide(e.target.value as "Buy" | "Sell");
                }}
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
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={orderType}
                onChange={(e) =>
                  setOrderType(
                    e.target.value as
                      | "Market"
                      | "Limit"
                      | "Stop"
                      | "StopLimit"
                      | "TrailingStop",
                  )
                }
              >
                <option value="Market">{t("orderTypeMarket")}</option>
                <option value="Limit">{t("orderTypeLimit")}</option>
                <option value="Stop">{t("orderTypeStop")}</option>
                <option value="StopLimit">{t("orderTypeStopLimit")}</option>
                <option value="TrailingStop">
                  {t("orderTypeTrailingStop")}
                </option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelQuantity")}
              </label>
              <input
                type="number"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={Number.isFinite(quantity) ? String(quantity) : ""}
                onChange={(e) => setQuantity(Number(e.target.value))}
                min={0}
                max={
                  side === "Sell" && selectedHolding
                    ? selectedHolding.quantity
                    : undefined
                }
                step={
                  assetClass === "Stock" || assetClass === "Bond" ? 1 : 0.0001
                }
              />
              {side === "Sell" && selectedHolding && quantity > selectedHolding.quantity && (
                <p className="text-[10px] text-rose-400">{t("qtyExceedsHolding")}</p>
              )}
            </div>
          </div>

          {/* Phase 4: Limit Price / Stop Price / Trailing Stop */}
          <div className="grid grid-cols-2 gap-3">
            {needsLimitPrice && (
              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  {t("limitPrice")}
                </label>
                <MoneyInput
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={limitPrice === "" ? "" : limitPrice}
                  onChange={(raw) =>
                    setLimitPrice(raw === "" ? "" : Number(raw))
                  }
                />
              </div>
            )}
            {needsStopPrice && (
              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  {t("stopPrice")}
                </label>
                <MoneyInput
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={stopPrice === "" ? "" : stopPrice}
                  onChange={(raw) =>
                    setStopPrice(raw === "" ? "" : Number(raw))
                  }
                />
              </div>
            )}
            {needsTrailingPercent && (
              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  {t("trailingStopPercent")}
                </label>
                <input
                  type="number"
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={
                    trailingStopPercent === ""
                      ? ""
                      : String(trailingStopPercent)
                  }
                  onChange={(e) =>
                    setTrailingStopPercent(
                      e.target.value === "" ? "" : Number(e.target.value),
                    )
                  }
                  min={0}
                  max={100}
                  step={0.1}
                />
              </div>
            )}
          </div>

          {/* Phase 4: Time-in-Force & Settlement Date */}
          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelTimeInForce")}
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={timeInForce}
                onChange={(e) => setTimeInForce(e.target.value)}
              >
                <option value="Day">{t("tifDay")}</option>
                <option value="GTC">{t("tifGTC")}</option>
                <option value="IOC">{t("tifIOC")}</option>
                <option value="FOK">{t("tifFOK")}</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("labelSettlementDate")}
              </label>
              <input
                type="date"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={settlementDate}
                onChange={(e) => setSettlementDate(e.target.value)}
              />
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("notes")}
            </label>
            <textarea
              className="min-h-20 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder={t("notesPlaceholder")}
            />
          </div>

          {props.errorMessage && (
            <p className="text-xs text-rose-400 font-medium">
              {props.errorMessage}
            </p>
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
                  portfolioId: selectedPortfolioId,
                  side,
                  symbol,
                  assetClass,
                  orderType,
                  quantity,
                  limitPrice: needsLimitPrice
                    ? limitPrice === ""
                      ? null
                      : limitPrice
                    : null,
                  notes: notes.trim() ? notes : null,
                  timeInForce,
                  stopPrice: needsStopPrice
                    ? stopPrice === ""
                      ? null
                      : stopPrice
                    : null,
                  trailingStopPercent: needsTrailingPercent
                    ? trailingStopPercent === ""
                      ? null
                      : trailingStopPercent
                    : null,
                  settlementDate: settlementDate || null,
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

// ──────────────────────────────────────────────
// Phase 4: Amend Order Modal
// ──────────────────────────────────────────────

function AmendOrderModal(props: {
  order: TradingOrder;
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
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
  const tc = useTranslations("Common");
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

  const handleSubmit = () => {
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
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-lg mg-card border border-[var(--mg-border)] shadow-2xl max-h-[90vh] overflow-y-auto">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              {t("amendOrderTitle")}
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              {order.symbol} • {orderSideLabel(t, order.side)} •{" "}
              {orderTypeLabel(t, order.orderType)}
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            {tc("close")}
          </button>
        </div>

        <div className="space-y-4">
          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("labelQuantity")}
            </label>
            <input
              type="number"
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={newQuantity === "" ? "" : String(newQuantity)}
              onChange={(e) =>
                setNewQuantity(
                  e.target.value === "" ? "" : Number(e.target.value),
                )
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
                onChange={(raw) =>
                  setNewLimitPrice(raw === "" ? "" : Number(raw))
                }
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
                onChange={(raw) =>
                  setNewStopPrice(raw === "" ? "" : Number(raw))
                }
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
                  newTrailingStopPercent === ""
                    ? ""
                    : String(newTrailingStopPercent)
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
            <p className="text-xs text-rose-400 font-medium">
              {props.errorMessage}
            </p>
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
              onClick={handleSubmit}
            >
              {props.isLoading ? t("amending") : t("amendOrder")}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}

// ──────────────────────────────────────────────
// Phase 4: Add Commission Modal
// ──────────────────────────────────────────────

function AddCommissionModal(props: {
  orderId: string;
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (data: {
    commissionType: string;
    amount: number;
    currency?: string;
    executionId?: string | null;
    description?: string | null;
  }) => void;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");

  const [commissionType, setCommissionType] = React.useState("Broker");
  const [amount, setAmount] = React.useState<number>(0);
  const [currency, setCurrency] = React.useState("USD");
  const [description, setDescription] = React.useState("");

  const canSubmit = amount > 0;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-md mg-card border border-[var(--mg-border)] shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              {t("addCommissionTitle")}
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              {t("addCommissionSubtitle")}
              {props.orderId.slice(0, 8)}
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            {tc("close")}
          </button>
        </div>

        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("commissionType")}
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={commissionType}
                onChange={(e) => setCommissionType(e.target.value)}
              >
                <option value="Broker">{t("commissionBroker")}</option>
                <option value="Exchange">{t("commissionExchange")}</option>
                <option value="Tax">{t("commissionTax")}</option>
                <option value="Fee">{t("commissionFee")}</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("currency")}
              </label>
              <input
                type="text"
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={currency}
                onChange={(e) => setCurrency(e.target.value)}
              />
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("amount")} <span className="text-rose-400">*</span>
            </label>
            <MoneyInput
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={amount || ""}
              onChange={(raw) => setAmount(raw === "" ? 0 : Number(raw))}
            />
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("description")}
            </label>
            <input
              type="text"
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t("descriptionPlaceholder")}
            />
          </div>

          {props.errorMessage && (
            <p className="text-xs text-rose-400 font-medium">
              {props.errorMessage}
            </p>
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
                  commissionType,
                  amount,
                  currency: currency || "USD",
                  executionId: null,
                  description: description.trim() || null,
                })
              }
            >
              {props.isLoading ? t("adding") : t("addCommission")}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
