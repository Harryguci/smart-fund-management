"use client";

import * as React from "react";
import Link from "next/link";
import type { Route } from "next";
import { useParams } from "next/navigation";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { message } from "antd";
import { ArrowLeft } from "lucide-react";
import {
  amendTradingOrder,
  addTradingOrderCommission,
  approveTradingOrder,
  cancelTradingOrder,
  getTradingOrderAmendments,
  getTradingOrderCommissions,
  rejectTradingOrder,
  submitTradingOrder,
} from "@/lib/api/admin/trading";
import type { AmendmentDto, OrderCommissionDto } from "@/lib/api/admin/types";
import { usePermissions } from "@/lib/auth/permissions";
import { useTradingOrder } from "@/features/trading/queries/use-trading-order";
import { useTradingOrderHistory } from "@/features/trading/queries/use-trading-orders";
import {
  useRecordTradingExecutionMutation,
  useTradingExecutions,
} from "@/features/trading/queries/use-trading-executions";
import { OrderStatusStepper } from "@/features/trading/components/order-status-stepper";
import { OrderSummaryCard } from "@/features/trading/components/order-summary-card";
import { OrderAmendForm } from "@/features/trading/components/order-amend-form";
import { RecordExecutionForm } from "@/features/trading/components/record-execution-form";
import { RejectCancelDialog } from "@/features/trading/components/reject-cancel-dialog";
import { AddCommissionForm } from "@/features/trading/components/add-commission-form";
import { OrderExecutionsList } from "@/features/trading/components/order-executions-list";
import { OrderHistoryTimeline } from "@/features/trading/components/order-history-timeline";
import { IlliquidAppraisalPanel } from "@/features/trading/components/illiquid-appraisal-panel";
import {
  canAmend,
  canCancel,
  canRecordExecution,
  formatStatusBadge,
  isIlliquid,
  isTerminalStatus,
} from "@/features/trading/lib/order-workflow";
import {
  commissionTypeLabel,
  orderSideLabel,
  orderStatusLabel,
} from "@/features/trading/lib/order-labels";

type SideTab = "overview" | "executions" | "amendments" | "commissions" | "history";

export default function AdminOrderWorkflowPage() {
  const params = useParams();
  const orderId = params.orderId as string;
  const t = useTranslations("AdminOrders");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();
  const { hasPermission } = usePermissions();

  const canSubmit = hasPermission("SmartFund.Portfolio.Orders.Submit");
  const canApprove = hasPermission("SmartFund.Portfolio.Orders.Approve");
  const canReject = hasPermission("SmartFund.Portfolio.Orders.Reject");
  const canCancelPerm = hasPermission("SmartFund.Portfolio.Orders.Cancel");
  const canRecordExecutionPerm = hasPermission(
    "SmartFund.Portfolio.Executions.Record",
  );

  const [sideTab, setSideTab] = React.useState<SideTab>("overview");
  const [showAmendForm, setShowAmendForm] = React.useState(false);
  const [showCommissionForm, setShowCommissionForm] = React.useState(false);
  const [rejectCancelDialog, setRejectCancelDialog] = React.useState<
    "reject" | "cancel" | null
  >(null);
  const [appraisalDismissed, setAppraisalDismissed] = React.useState(false);

  const orderQuery = useTradingOrder(orderId);
  const order = orderQuery.data;
  const historyQuery = useTradingOrderHistory(orderId);
  const executionsQuery = useTradingExecutions(orderId);
  const recordExecutionMutation = useRecordTradingExecutionMutation(orderId);

  const amendmentsQuery = useQuery({
    queryKey: ["admin", "trading", "orders", orderId, "amendments"],
    queryFn: () => getTradingOrderAmendments(accessToken ?? "", orderId),
    enabled: Boolean(accessToken) && sideTab === "amendments",
  });

  const commissionsQuery = useQuery({
    queryKey: ["admin", "trading", "orders", orderId, "commissions"],
    queryFn: () => getTradingOrderCommissions(accessToken ?? "", orderId),
    enabled: Boolean(accessToken) && sideTab === "commissions",
  });

  const invalidateOrder = React.useCallback(() => {
    queryClient.invalidateQueries({
      queryKey: ["admin", "trading", "orders", orderId],
    });
    queryClient.invalidateQueries({
      queryKey: ["admin", "trading", "orders"],
    });
    queryClient.invalidateQueries({
      queryKey: ["admin", "trading", "orders", orderId, "history"],
    });
  }, [queryClient, orderId]);

  const transitionMutation = useMutation({
    mutationFn: async (action: {
      type: "submit" | "approve" | "reject" | "cancel";
      reason?: string | null;
    }) => {
      const token = accessToken ?? "";
      switch (action.type) {
        case "submit":
          return submitTradingOrder(token, orderId);
        case "approve":
          return approveTradingOrder(token, orderId);
        case "reject":
          return rejectTradingOrder(token, orderId, action.reason);
        case "cancel":
          return cancelTradingOrder(token, orderId, action.reason);
      }
    },
    onSuccess: () => {
      invalidateOrder();
      setRejectCancelDialog(null);
      message.success(t("actionSuccess"));
    },
    onError: () => {
      message.error(t("actionFailed"));
    },
  });

  const amendMutation = useMutation({
    mutationFn: (data: Parameters<typeof amendTradingOrder>[2]) =>
      amendTradingOrder(accessToken ?? "", orderId, data),
    onSuccess: () => {
      invalidateOrder();
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId, "amendments"],
      });
      setShowAmendForm(false);
      message.success(t("amendOrder"));
    },
    onError: () => {
      message.error(t("failedAmend"));
    },
  });

  const addCommissionMutation = useMutation({
    mutationFn: (data: Parameters<typeof addTradingOrderCommission>[2]) =>
      addTradingOrderCommission(accessToken ?? "", orderId, data),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId, "commissions"],
      });
      setShowCommissionForm(false);
      message.success(t("addCommission"));
    },
    onError: () => {
      message.error(t("failedAddCommission"));
    },
  });

  const showIlliquidAppraisal =
    order &&
    order.status === "Completed" &&
    order.side === "Buy" &&
    isIlliquid(order.assetClass) &&
    !appraisalDismissed;

  if (orderQuery.isLoading) {
    return (
      <section className="space-y-6">
        <div className="h-8 w-48 animate-pulse rounded-lg bg-[var(--mg-bg-subtle)]" />
        <div className="h-32 w-full animate-pulse rounded-2xl bg-[var(--mg-bg-subtle)]" />
      </section>
    );
  }

  if (orderQuery.error || !order) {
    return (
      <section className="space-y-6">
        <Link
          href={"/admin/orders" as Route}
          className="inline-flex items-center gap-2 text-xs font-bold text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
        >
          <ArrowLeft className="w-4 h-4" />
          {t("backToOrders")}
        </Link>
        <div className="mg-card">
          <p className="text-sm text-rose-400">{t("failedOrders")}</p>
        </div>
      </section>
    );
  }

  return (
    <section className="space-y-6">
      <Link
        href={"/admin/orders" as Route}
        className="inline-flex items-center gap-2 text-xs font-bold text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
      >
        <ArrowLeft className="w-4 h-4" />
        {t("backToOrders")}
      </Link>

      <div className="flex flex-col gap-2 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className="mg-heading-lg tracking-tight">{t("workflowTitle")}</h1>
          <p className="text-sm text-[var(--mg-text-secondary)] mt-1">
            {orderSideLabel(t, order.side)} {order.quantity.toLocaleString()}{" "}
            {order.symbol}
          </p>
        </div>
        <span className={`mg-badge ${formatStatusBadge(order.status)}`}>
          {orderStatusLabel(t, order.status)}
        </span>
      </div>

      <div className="mg-card">
        <OrderStatusStepper status={order.status} />
      </div>

      <div className="grid grid-cols-1 gap-6 xl:grid-cols-[1.2fr_1fr]">
        <div className="space-y-6">
          {!isTerminalStatus(order.status) && order.status === "Draft" && (
            <WorkflowPanel title={t("draftActionsTitle")}>
              <div className="flex flex-wrap gap-2">
                {canSubmit && (
                  <button
                    className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                    disabled={transitionMutation.isPending}
                    onClick={() =>
                      transitionMutation.mutate({ type: "submit" })
                    }
                  >
                    {t("submitForReview")}
                  </button>
                )}
                {canCancelPerm && canCancel(order.status) && (
                  <button
                    className="mg-button h-10 px-4 text-xs font-bold text-rose-300 disabled:opacity-50"
                    disabled={transitionMutation.isPending}
                    onClick={() => setRejectCancelDialog("cancel")}
                  >
                    {t("cancel")}
                  </button>
                )}
              </div>
              {canAmend(order.status) && (
                <div className="mt-4 pt-4 border-t border-[var(--mg-border)]">
                  <button
                    type="button"
                    className="text-xs font-bold text-[var(--mg-accent-start)] mb-3"
                    onClick={() => setShowAmendForm((v) => !v)}
                  >
                    {showAmendForm ? t("hideAmendForm") : t("showAmendForm")}
                  </button>
                  {showAmendForm && (
                    <OrderAmendForm
                      order={order}
                      isLoading={amendMutation.isPending}
                      errorMessage={
                        amendMutation.error ? t("failedAmend") : null
                      }
                      onSubmit={(data) => amendMutation.mutate(data)}
                    />
                  )}
                </div>
              )}
            </WorkflowPanel>
          )}

          {!isTerminalStatus(order.status) && order.status === "Submitted" && (
            <WorkflowPanel title={t("reviewActionsTitle")}>
              <div className="flex flex-wrap gap-2">
                {canApprove && (
                  <button
                    className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                    disabled={transitionMutation.isPending}
                    onClick={() =>
                      transitionMutation.mutate({ type: "approve" })
                    }
                  >
                    {t("approve")}
                  </button>
                )}
                {canReject && (
                  <button
                    className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                    disabled={transitionMutation.isPending}
                    onClick={() => setRejectCancelDialog("reject")}
                  >
                    {t("reject")}
                  </button>
                )}
                {canCancelPerm && canCancel(order.status) && (
                  <button
                    className="mg-button h-10 px-4 text-xs font-bold text-rose-300 disabled:opacity-50"
                    disabled={transitionMutation.isPending}
                    onClick={() => setRejectCancelDialog("cancel")}
                  >
                    {t("cancel")}
                  </button>
                )}
              </div>
            </WorkflowPanel>
          )}

          {!isTerminalStatus(order.status) &&
            (order.status === "Approved" ||
              order.status === "PartiallyExecuted") && (
              <WorkflowPanel
                title={
                  order.status === "Approved"
                    ? t("approvedActionsTitle")
                    : t("stepExecution")
                }
              >
                {canCancelPerm &&
                  canCancel(order.status) &&
                  order.status === "Approved" && (
                    <div className="mb-4">
                      <button
                        className="mg-button h-8 px-3 text-[11px] font-bold text-rose-300 disabled:opacity-50"
                        disabled={transitionMutation.isPending}
                        onClick={() => setRejectCancelDialog("cancel")}
                      >
                        {t("cancel")}
                      </button>
                    </div>
                  )}

                {canAmend(order.status) && (
                  <div className="mb-4 pb-4 border-b border-[var(--mg-border)]">
                    <button
                      type="button"
                      className="text-xs font-bold text-[var(--mg-accent-start)] mb-3"
                      onClick={() => setShowAmendForm((v) => !v)}
                    >
                      {showAmendForm ? t("hideAmendForm") : t("showAmendForm")}
                    </button>
                    {showAmendForm && (
                      <OrderAmendForm
                        order={order}
                        isLoading={amendMutation.isPending}
                        errorMessage={
                          amendMutation.error ? t("failedAmend") : null
                        }
                        onSubmit={(data) => amendMutation.mutate(data)}
                      />
                    )}
                  </div>
                )}

                {canRecordExecutionPerm && canRecordExecution(order.status) && (
                  <RecordExecutionForm
                    order={order}
                    isLoading={recordExecutionMutation.isPending}
                    errorMessage={
                      recordExecutionMutation.error instanceof Error
                        ? recordExecutionMutation.error.message
                        : recordExecutionMutation.error
                          ? t("failedRecordExecution")
                          : null
                    }
                    onSubmit={(payload) =>
                      recordExecutionMutation.mutate(payload, {
                        onSuccess: () => {
                          message.success(t("recordExecution"));
                          invalidateOrder();
                        },
                      })
                    }
                  />
                )}
              </WorkflowPanel>
            )}

          {order.status === "Completed" && (
            <WorkflowPanel title={t("completeActionsTitle")}>
              <button
                type="button"
                className="text-xs font-bold text-[var(--mg-accent-start)] mb-3"
                onClick={() => setShowCommissionForm((v) => !v)}
              >
                {showCommissionForm
                  ? t("hideCommissionForm")
                  : t("showCommissionForm")}
              </button>
              {showCommissionForm && (
                <AddCommissionForm
                  orderId={order.orderId}
                  isLoading={addCommissionMutation.isPending}
                  errorMessage={
                    addCommissionMutation.error
                      ? t("failedAddCommission")
                      : null
                  }
                  onSubmit={(data) => addCommissionMutation.mutate(data)}
                />
              )}
            </WorkflowPanel>
          )}

          {showIlliquidAppraisal && (
            <IlliquidAppraisalPanel
              order={order}
              executions={executionsQuery.data}
              dismissed={appraisalDismissed}
              onDismiss={() => setAppraisalDismissed(true)}
            />
          )}
        </div>

        <div className="space-y-4">
          <div className="flex gap-1 flex-wrap border-b border-[var(--mg-border-ghost)] pb-2">
            {(
              [
                "overview",
                "executions",
                "amendments",
                "commissions",
                "history",
              ] as const
            ).map((tab) => (
              <button
                key={tab}
                onClick={() => setSideTab(tab)}
                className={`px-3 py-1.5 text-[10px] font-bold uppercase tracking-widest rounded-lg transition-all ${
                  sideTab === tab
                    ? "bg-[var(--mg-accent-start)]/20 text-[var(--mg-accent-start)]"
                    : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)]"
                }`}
              >
                {tab === "overview"
                  ? t("tabOverview")
                  : tab === "executions"
                    ? t("tabExecutions")
                    : tab === "amendments"
                      ? t("tabAmendments")
                      : tab === "commissions"
                        ? t("tabCommissions")
                        : t("tabHistory")}
              </button>
            ))}
          </div>

          {sideTab === "overview" && <OrderSummaryCard order={order} />}

          {sideTab === "executions" && (
            <OrderExecutionsList
              executions={executionsQuery.data}
              isLoading={executionsQuery.isLoading}
              error={executionsQuery.error}
            />
          )}

          {sideTab === "amendments" && (
            <AmendmentsList
              amendments={amendmentsQuery.data}
              isLoading={amendmentsQuery.isLoading}
              error={amendmentsQuery.error}
            />
          )}

          {sideTab === "commissions" && (
            <CommissionsList
              commissions={commissionsQuery.data}
              isLoading={commissionsQuery.isLoading}
              error={commissionsQuery.error}
            />
          )}

          {sideTab === "history" && (
            <OrderHistoryTimeline
              history={historyQuery.data}
              isLoading={historyQuery.isLoading}
              error={historyQuery.error}
            />
          )}
        </div>
      </div>

      <RejectCancelDialog
        open={rejectCancelDialog !== null}
        mode={rejectCancelDialog ?? "reject"}
        isLoading={transitionMutation.isPending}
        onClose={() => setRejectCancelDialog(null)}
        onConfirm={(reason) => {
          if (rejectCancelDialog === "reject") {
            transitionMutation.mutate({ type: "reject", reason });
          } else if (rejectCancelDialog === "cancel") {
            transitionMutation.mutate({ type: "cancel", reason });
          }
        }}
      />
    </section>
  );
}

function WorkflowPanel({
  title,
  children,
}: {
  title: string;
  children: React.ReactNode;
}) {
  return (
    <div className="mg-card">
      <h3 className="text-sm font-bold text-[var(--mg-text-primary)] mb-4">
        {title}
      </h3>
      {children}
    </div>
  );
}

function AmendmentsList({
  amendments,
  isLoading,
  error,
}: {
  amendments: AmendmentDto[] | undefined;
  isLoading: boolean;
  error: Error | null;
}) {
  const t = useTranslations("AdminOrders");

  if (isLoading) {
    return (
      <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
    );
  }
  if (error) {
    return <p className="text-xs text-rose-400">{t("failedAmendments")}</p>;
  }
  if (!amendments || amendments.length === 0) {
    return (
      <p className="text-xs text-[var(--mg-text-muted)]">{t("noAmendments")}</p>
    );
  }

  return (
    <div className="space-y-2">
      {amendments.map((amendment) => (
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
          {amendment.reason && (
            <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
              {t("reason")}: {amendment.reason}
            </div>
          )}
          <div className="mt-1 text-[10px] text-[var(--mg-text-muted)]">
            {t("changedBy")}: {amendment.changedBy}
          </div>
        </div>
      ))}
    </div>
  );
}

function CommissionsList({
  commissions,
  isLoading,
  error,
}: {
  commissions: OrderCommissionDto[] | undefined;
  isLoading: boolean;
  error: Error | null;
}) {
  const t = useTranslations("AdminOrders");

  if (isLoading) {
    return (
      <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
    );
  }
  if (error) {
    return <p className="text-xs text-rose-400">{t("failedCommissions")}</p>;
  }
  if (!commissions || commissions.length === 0) {
    return (
      <p className="text-xs text-[var(--mg-text-muted)]">{t("noCommissions")}</p>
    );
  }

  return (
    <div className="space-y-2">
      {commissions.map((commission) => (
        <div
          key={commission.commissionId}
          className="p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
        >
          <div className="flex items-center justify-between">
            <span className="mg-badge mg-badge-accent text-[10px]">
              {commissionTypeLabel(t, commission.commissionType)}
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
        </div>
      ))}
    </div>
  );
}
