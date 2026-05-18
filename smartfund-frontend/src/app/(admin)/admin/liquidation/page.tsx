"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  Plus,
  Filter,
  History,
  AlertCircle,
  RefreshCw,
  BarChart3,
  Layers,
  Package,
} from "lucide-react";
import { MoneyInput } from "@/components/money-input";
import { usePermissions } from "@/lib/auth/permissions";
import {
  createLiquidationPlan,
  updateLiquidationPlan,
  submitLiquidationPlan,
  approveLiquidationPlan,
  rejectLiquidationPlan,
  executeLiquidationPlan,
  cancelLiquidationPlan,
  retryLiquidationTask,
  cancelLiquidationTask,
  assignTaxLots,
  createBulkOrders,
} from "@/lib/api/admin/trading";
import type {
  LiquidationPlan,
  LiquidationPlanStatus,
  LiquidationType,
  LiquidationTask,
  LiquidationTaskStatus,
  TaxLotSelectionStrategy,
} from "@/lib/api/admin/types";
import {
  useLiquidationPlans,
  useLiquidationPlan,
  useLiquidationPlanTasks,
  useLiquidationPlanTaxLots,
  useLiquidationProgress,
  useTaxLotStrategies,
} from "@/features/trading/queries/use-liquidation";

const STATUS_OPTIONS: LiquidationPlanStatus[] = [
  "Draft",
  "Submitted",
  "Approved",
  "Executing",
  "Completed",
  "Cancelled",
  "Failed",
  "Rejected",
];

const LIQUIDATION_TYPE_OPTIONS: LiquidationType[] = [
  "FullDivestment",
  "PartialDivestment",
  "Rebalancing",
  "ForcedLiquidation",
];

const STRATEGY_OPTIONS: TaxLotSelectionStrategy[] = [
  "FIFO",
  "LIFO",
  "HighestCost",
  "SpecificIdentification",
  "WeightedAverage",
];

function formatStatusBadge(status: LiquidationPlanStatus) {
  switch (status) {
    case "Approved":
    case "Completed":
      return "mg-badge-success";
    case "Rejected":
    case "Cancelled":
    case "Failed":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    case "Submitted":
      return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    case "Executing":
      return "bg-sky-500/10 text-sky-400 border border-sky-500/20";
    default:
      return "mg-badge-accent";
  }
}

function formatTaskStatusBadge(status: LiquidationTaskStatus) {
  switch (status) {
    case "Completed":
      return "mg-badge-success";
    case "Failed":
    case "Cancelled":
      return "bg-rose-500/10 text-rose-400 border border-rose-500/20";
    case "Executing":
    case "GeneratingOrders":
      return "bg-sky-500/10 text-sky-400 border border-sky-500/20";
    case "OrdersCreated":
      return "bg-indigo-500/10 text-indigo-400 border border-indigo-500/20";
    default:
      return "mg-badge-accent";
  }
}

function formatLiquidationType(type: LiquidationType) {
  switch (type) {
    case "FullDivestment":
      return "Full Divestment";
    case "PartialDivestment":
      return "Partial Divestment";
    case "Rebalancing":
      return "Rebalancing";
    case "ForcedLiquidation":
      return "Forced Liquidation";
    default:
      return type;
  }
}

function formatStrategy(strategy: TaxLotSelectionStrategy) {
  switch (strategy) {
    case "FIFO":
      return "FIFO";
    case "LIFO":
      return "LIFO";
    case "HighestCost":
      return "Highest Cost";
    case "SpecificIdentification":
      return "Specific ID";
    case "WeightedAverage":
      return "Weighted Avg";
    default:
      return strategy;
  }
}

export default function AdminLiquidationPage() {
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

  const [status, setStatus] = React.useState<LiquidationPlanStatus | "">("");
  const [liquidationType, setLiquidationType] = React.useState<
    LiquidationType | ""
  >("");
  const [portfolioId, setPortfolioId] = React.useState<string>("");
  const [selectedPlan, setSelectedPlan] =
    React.useState<LiquidationPlan | null>(null);
  const [isCreateOpen, setIsCreateOpen] = React.useState(false);
  const [expandedTask, setExpandedTask] = React.useState<string | null>(null);
  const [isAssignTaxLotsOpen, setIsAssignTaxLotsOpen] = React.useState(false);
  const [isCreateBulkOrdersOpen, setIsCreateBulkOrdersOpen] =
    React.useState(false);
  const [assignSymbol, setAssignSymbol] = React.useState("");
  const [assignQuantity, setAssignQuantity] = React.useState(0);
  const [assignStrategy, setAssignStrategy] = React.useState<
    TaxLotSelectionStrategy | ""
  >("");

  const plansQuery = useLiquidationPlans({
    status: status || undefined,
    liquidationType: liquidationType || undefined,
    portfolioId: portfolioId || undefined,
    page: 1,
    pageSize: 100,
  });

  const planDetailQuery = useLiquidationPlan(selectedPlan?.planId ?? null);
  const tasksQuery = useLiquidationPlanTasks(selectedPlan?.planId ?? null);
  const taxLotsQuery = useLiquidationPlanTaxLots(selectedPlan?.planId ?? null);
  const progressQuery = useLiquidationProgress(selectedPlan?.planId ?? null);
  const strategiesQuery = useTaxLotStrategies();

  // Invalidate all liquidation queries
  const invalidateAll = React.useCallback(() => {
    queryClient.invalidateQueries({
      queryKey: ["admin", "trading", "liquidation"],
    });
  }, [queryClient]);

  const createMutation = useMutation({
    mutationFn: async (payload: {
      portfolioId: string;
      name: string;
      liquidationType: LiquidationType;
      targetPercentage?: number | null;
      targetAmount?: number | null;
      targetCompletionDate?: string | null;
      taxLotStrategy?: TaxLotSelectionStrategy;
      allowPartialExecution?: boolean;
      notes?: string | null;
    }) => createLiquidationPlan(accessToken ?? "", payload),
    onSuccess: () => {
      invalidateAll();
      setIsCreateOpen(false);
    },
  });

  const updateMutation = useMutation({
    mutationFn: async (payload: {
      planId: string;
      name?: string | null;
      description?: string | null;
      targetPercentage?: number | null;
      targetAmount?: number | null;
      targetCompletionDate?: string | null;
      taxLotStrategy?: TaxLotSelectionStrategy | null;
      allowPartialExecution?: boolean | null;
      notes?: string | null;
    }) => updateLiquidationPlan(accessToken ?? "", payload.planId, payload),
    onSuccess: () => {
      invalidateAll();
    },
  });

  const transitionMutation = useMutation({
    mutationFn: async (action: {
      type: "submit" | "approve" | "reject" | "execute" | "cancel";
      planId: string;
      reason?: string | null;
    }) => {
      const token = accessToken ?? "";
      switch (action.type) {
        case "submit":
          return submitLiquidationPlan(token, action.planId);
        case "approve":
          return approveLiquidationPlan(token, action.planId);
        case "reject":
          return rejectLiquidationPlan(token, action.planId, {
            reason: action.reason ?? "",
          });
        case "execute":
          return executeLiquidationPlan(token, action.planId);
        case "cancel":
          return cancelLiquidationPlan(token, action.planId, {
            reason: action.reason ?? "",
          });
      }
    },
    onSuccess: (updated) => {
      invalidateAll();
      setSelectedPlan(updated);
    },
  });

  const assignTaxLotsMutation = useMutation({
    mutationFn: async () => {
      if (!selectedPlan) throw new Error("No plan selected");
      return assignTaxLots(accessToken ?? "", selectedPlan.planId, {
        planId: selectedPlan.planId,
        symbol: assignSymbol,
        quantity: assignQuantity,
        strategy: assignStrategy
          ? (assignStrategy as TaxLotSelectionStrategy)
          : undefined,
      });
    },
    onSuccess: () => {
      invalidateAll();
      setIsAssignTaxLotsOpen(false);
      setAssignSymbol("");
      setAssignQuantity(0);
      setAssignStrategy("");
    },
  });

  const createBulkOrdersMutation = useMutation({
    mutationFn: async (payload: { taskIds: string[] }) => {
      if (!selectedPlan) throw new Error("No plan selected");
      return createBulkOrders(accessToken ?? "", selectedPlan.planId, {
        planId: selectedPlan.planId,
        taskIds: payload.taskIds,
      });
    },
    onSuccess: () => {
      invalidateAll();
      setIsCreateBulkOrdersOpen(false);
    },
  });

  const retryTaskMutation = useMutation({
    mutationFn: async (taskId: string) =>
      retryLiquidationTask(accessToken ?? "", taskId),
    onSuccess: () => invalidateAll(),
  });

  const cancelTaskMutation = useMutation({
    mutationFn: async (payload: { taskId: string; reason: string }) =>
      cancelLiquidationTask(accessToken ?? "", payload.taskId, {
        reason: payload.reason,
      }),
    onSuccess: () => invalidateAll(),
  });

  const plan = planDetailQuery.data ?? selectedPlan;

  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-1">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="mg-heading-lg tracking-tight">
              Liquidation Plans
            </h2>
            <p className="text-sm text-[var(--mg-text-secondary)]">
              Create, manage, and execute divestment and asset liquidation plans
              with tax lot strategies.
            </p>
          </div>
          {canCreate && (
            <button
              onClick={() => setIsCreateOpen(true)}
              className="mg-button mg-button-primary h-10 px-4 text-sm font-bold inline-flex items-center gap-2"
            >
              <Plus className="w-4 h-4" />
              New plan
            </button>
          )}
        </div>
      </div>

      {/* Permission Gate */}
      {!canView && (
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">
            You do not have permission to view liquidation plans.
          </p>
        </div>
      )}

      {/* Filters */}
      {canView && (
        <div className="flex flex-wrap items-center gap-4 bg-[var(--mg-bg-subtle)] p-5 rounded-2xl border border-[var(--mg-border-ghost)]">
          <div className="flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
            <Filter className="w-3 h-3" />
            Filters
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <select
              className="h-10 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={status}
              onChange={(e) =>
                setStatus((e.target.value as LiquidationPlanStatus) || "")
              }
            >
              <option value="">All statuses</option>
              {STATUS_OPTIONS.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>

            <select
              className="h-10 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={liquidationType}
              onChange={(e) =>
                setLiquidationType((e.target.value as LiquidationType) || "")
              }
            >
              <option value="">All types</option>
              {LIQUIDATION_TYPE_OPTIONS.map((t) => (
                <option key={t} value={t}>
                  {formatLiquidationType(t)}
                </option>
              ))}
            </select>

            <input
              type="text"
              placeholder="Portfolio ID (optional)"
              className="h-10 w-[260px] bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={portfolioId}
              onChange={(e) => setPortfolioId(e.target.value)}
            />
          </div>
        </div>
      )}

      {/* Main Content */}
      {canView && (
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_480px]">
          {/* Plans List */}
          <div className="mg-card p-0 overflow-hidden">
            <div className="bg-[var(--mg-bg-subtle)] px-6 py-3 border-b border-[var(--mg-border-ghost)] flex items-center justify-between">
              <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-[var(--mg-text-muted)]">
                Plans
              </span>
              <span className="mg-badge mg-badge-accent font-bold">
                {plansQuery.data?.length ?? 0} records
              </span>
            </div>

            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                <thead className="bg-[var(--mg-bg-subtle)]">
                  <tr>
                    <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Plan
                    </th>
                    <th className="px-6 py-4 text-left text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Type
                    </th>
                    <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Tasks
                    </th>
                    <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Progress
                    </th>
                    <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Executed
                    </th>
                    <th className="px-6 py-4 text-right text-[10px] font-bold uppercase tracking-[0.1em] text-[var(--mg-text-muted)]">
                      Status
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                  {plansQuery.isLoading && (
                    <tr>
                      <td colSpan={6} className="px-6 py-20 text-center">
                        <div className="w-8 h-8 mx-auto rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin mb-3" />
                        <span className="text-xs text-[var(--mg-text-muted)] font-bold uppercase tracking-widest">
                          Loading...
                        </span>
                      </td>
                    </tr>
                  )}
                  {plansQuery.error && (
                    <tr>
                      <td
                        colSpan={6}
                        className="px-6 py-20 text-center text-sm text-rose-400 font-medium"
                      >
                        Failed to load liquidation plans.
                      </td>
                    </tr>
                  )}
                  {!plansQuery.isLoading && plansQuery.data?.length === 0 && (
                    <tr>
                      <td
                        colSpan={6}
                        className="px-6 py-20 text-center text-sm text-[var(--mg-text-muted)] font-medium"
                      >
                        No liquidation plans found.
                      </td>
                    </tr>
                  )}
                  {plansQuery.data?.map((plan) => {
                    const isSelected = selectedPlan?.planId === plan.planId;
                    return (
                      <tr
                        key={plan.planId}
                        className={`transition-all duration-200 cursor-pointer group ${
                          isSelected
                            ? "bg-[var(--mg-accent-start)]/10"
                            : "hover:bg-[var(--mg-surface-hover)]"
                        }`}
                        onClick={() => setSelectedPlan(plan)}
                      >
                        <td className="px-6 py-5 align-middle">
                          <div className="flex flex-col">
                            <span className="text-sm font-bold text-[var(--mg-text-primary)] group-hover:text-[var(--mg-accent-start)] transition-colors">
                              {plan.name}
                            </span>
                            <span className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider mt-0.5">
                              {plan.planId.slice(0, 8)} •{" "}
                              {new Date(plan.createdAt).toLocaleString()}
                            </span>
                          </div>
                        </td>
                        <td className="px-6 py-5 align-middle">
                          <span className="mg-badge bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)] border border-[var(--mg-border)]">
                            {formatLiquidationType(plan.liquidationType)}
                          </span>
                        </td>
                        <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-primary)] mg-data">
                          {plan.completedTasks}/{plan.totalTasks}
                        </td>
                        <td className="px-6 py-5 text-right align-middle">
                          <div className="flex items-center justify-end gap-2">
                            <div className="w-16 h-1.5 bg-[var(--mg-border)] rounded-full overflow-hidden">
                              <div
                                className="h-full bg-gradient-to-r from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] rounded-full transition-all"
                                style={{ width: `${plan.progressPercentage}%` }}
                              />
                            </div>
                            <span className="text-[10px] font-bold text-[var(--mg-text-muted)] mg-data">
                              {plan.progressPercentage}%
                            </span>
                          </div>
                        </td>
                        <td className="px-6 py-5 text-right align-middle text-sm font-bold text-[var(--mg-text-secondary)] mg-data">
                          {plan.executedValue.toLocaleString(undefined, {
                            style: "currency",
                            currency: plan.currency,
                            maximumFractionDigits: 0,
                          })}
                        </td>
                        <td className="px-6 py-5 text-right align-middle">
                          <span
                            className={`mg-badge ${formatStatusBadge(plan.status)}`}
                          >
                            {plan.status}
                          </span>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>

          {/* Plan Detail Panel */}
          <div className="space-y-6">
            <div className="mg-card">
              <div className="flex items-center justify-between mb-4">
                <div className="flex items-center gap-2">
                  <BarChart3 className="w-4 h-4 text-[var(--mg-text-muted)]" />
                  <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                    Plan details
                  </h3>
                </div>
                {selectedPlan && (
                  <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                    {selectedPlan.name}
                  </span>
                )}
              </div>

              {selectedPlan && plan && (
                <div className="mb-4 p-4 rounded-2xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] space-y-3">
                  {/* Summary */}
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        Portfolio
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data break-all">
                        {plan.portfolioName ?? plan.portfolioId}
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        Created
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
                        {new Date(plan.createdAt).toLocaleString()}
                      </p>
                      <p className="text-[10px] text-[var(--mg-text-muted)] mt-1">
                        by {plan.createdBy}
                      </p>
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3 pt-2 border-t border-[var(--mg-border)]">
                    <div>
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        Type / Strategy
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">
                        <span className="mg-badge bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)] border border-[var(--mg-border)] text-[10px]">
                          {formatLiquidationType(plan.liquidationType)}
                        </span>
                        <span className="ml-1.5 mg-badge bg-[var(--mg-bg-subtle)] text-[var(--mg-text-secondary)] border border-[var(--mg-border)] text-[10px]">
                          {formatStrategy(plan.taxLotStrategy)}
                        </span>
                      </p>
                    </div>
                    <div className="text-right">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                        Target
                      </p>
                      <p className="mt-1 text-xs text-[var(--mg-text-secondary)] mg-data">
                        {plan.targetPercentage != null
                          ? `${plan.targetPercentage}%`
                          : plan.targetAmount != null
                            ? plan.targetAmount.toLocaleString(undefined, {
                                style: "currency",
                                currency: plan.currency,
                                maximumFractionDigits: 0,
                              })
                            : "—"}
                      </p>
                    </div>
                  </div>

                  {plan.description && (
                    <div className="pt-2 border-t border-[var(--mg-border)]">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] mb-1">
                        Description
                      </p>
                      <p className="text-xs text-[var(--mg-text-secondary)]">
                        {plan.description}
                      </p>
                    </div>
                  )}

                  {/* Progress */}
                  {progressQuery.data && (
                    <div className="pt-2 border-t border-[var(--mg-border)]">
                      <div className="flex items-center justify-between mb-1.5">
                        <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                          Progress
                        </p>
                        <span className="text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                          {progressQuery.data.progressPercentage}%
                        </span>
                      </div>
                      <div className="w-full h-2 bg-[var(--mg-border)] rounded-full overflow-hidden">
                        <div
                          className="h-full bg-gradient-to-r from-[var(--mg-accent-start)] to-[var(--mg-accent-end)] rounded-full transition-all"
                          style={{
                            width: `${progressQuery.data.progressPercentage}%`,
                          }}
                        />
                      </div>
                      <div className="flex items-center justify-between mt-1.5 text-[10px] text-[var(--mg-text-muted)]">
                        <span>
                          {progressQuery.data.completedTasks} completed
                        </span>
                        <span>{progressQuery.data.pendingTasks} pending</span>
                        <span>{progressQuery.data.failedTasks} failed</span>
                      </div>
                    </div>
                  )}

                  {/* Action Buttons */}
                  <div className="flex items-center justify-between pt-2 border-t border-[var(--mg-border)]">
                    <span className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">
                      Actions
                    </span>
                    <span
                      className={`mg-badge ${formatStatusBadge(plan.status)}`}
                    >
                      {plan.status}
                    </span>
                  </div>

                  <div className="grid grid-cols-2 gap-2">
                    <button
                      className="mg-button mg-button-primary h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canSubmit && plan.status === "Draft")
                      }
                      onClick={() =>
                        transitionMutation.mutate({
                          type: "submit",
                          planId: plan.planId,
                        })
                      }
                    >
                      Submit
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canApprove && plan.status === "Submitted")
                      }
                      onClick={() =>
                        transitionMutation.mutate({
                          type: "approve",
                          planId: plan.planId,
                        })
                      }
                    >
                      Approve
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canReject && plan.status === "Submitted")
                      }
                      onClick={() => {
                        const reason = window.prompt("Reject reason") ?? "";
                        if (!reason) return;
                        transitionMutation.mutate({
                          type: "reject",
                          planId: plan.planId,
                          reason,
                        });
                      }}
                    >
                      Reject
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold disabled:opacity-50"
                      disabled={
                        transitionMutation.isPending ||
                        !(canSubmit && plan.status === "Approved")
                      }
                      onClick={() =>
                        transitionMutation.mutate({
                          type: "execute",
                          planId: plan.planId,
                        })
                      }
                    >
                      Execute
                    </button>

                    <button
                      className="mg-button h-10 px-4 text-xs font-bold text-rose-300 hover:text-[var(--mg-danger)] hover:bg-rose-500/10 disabled:opacity-50 col-span-2"
                      disabled={
                        transitionMutation.isPending ||
                        !(
                          canCancel &&
                          ["Draft", "Submitted", "Approved"].includes(
                            plan.status,
                          )
                        )
                      }
                      onClick={() => {
                        const reason = window.prompt("Cancel reason") ?? "";
                        if (!reason) return;
                        transitionMutation.mutate({
                          type: "cancel",
                          planId: plan.planId,
                          reason,
                        });
                      }}
                    >
                      Cancel
                    </button>
                  </div>

                  {transitionMutation.error && (
                    <p className="text-xs text-rose-400 font-medium">
                      Failed to apply action.
                    </p>
                  )}

                  {/* Notes */}
                  {plan.notes && (
                    <div className="pt-2 border-t border-[var(--mg-border)]">
                      <p className="text-[10px] font-bold uppercase tracking-widest text-[var(--mg-text-muted)] mb-1">
                        Notes
                      </p>
                      <p className="text-xs text-[var(--mg-text-secondary)]">
                        {plan.notes}
                      </p>
                    </div>
                  )}
                </div>
              )}

              {!selectedPlan && (
                <p className="text-xs text-[var(--mg-text-muted)]">
                  Select a plan to view its details.
                </p>
              )}
            </div>

            {/* Tasks Section */}
            {selectedPlan && (
              <div className="mg-card">
                <div className="flex items-center justify-between mb-4">
                  <div className="flex items-center gap-2">
                    <Layers className="w-4 h-4 text-[var(--mg-text-muted)]" />
                    <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                      Tasks
                    </h3>
                  </div>
                  <div className="flex items-center gap-2">
                    {(plan?.status === "Approved" ||
                      plan?.status === "Draft") && (
                      <>
                        <button
                          className="mg-button h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                          disabled={assignTaxLotsMutation.isPending}
                          onClick={() => {
                            setIsAssignTaxLotsOpen(true);
                            // Pre-fill from first pending task if available
                            if (tasksQuery.data && tasksQuery.data.length > 0) {
                              const pendingTask = tasksQuery.data.find(
                                (t) => t.status === "Pending",
                              );
                              if (pendingTask) {
                                setAssignSymbol(pendingTask.symbol);
                                setAssignQuantity(pendingTask.targetQuantity);
                              }
                            }
                          }}
                        >
                          Assign tax lots
                        </button>
                        <button
                          className="mg-button mg-button-primary h-8 px-3 text-[11px] font-bold disabled:opacity-50"
                          disabled={createBulkOrdersMutation.isPending}
                          onClick={() => setIsCreateBulkOrdersOpen(true)}
                        >
                          <Package className="w-3 h-3 mr-1" />
                          Create orders
                        </button>
                      </>
                    )}
                  </div>
                </div>

                {tasksQuery.isLoading && (
                  <div className="h-16 w-full animate-pulse rounded-xl bg-[var(--mg-bg-subtle)]" />
                )}
                {tasksQuery.error && (
                  <p className="text-xs text-rose-400">Failed to load tasks.</p>
                )}
                {tasksQuery.data && tasksQuery.data.length === 0 && (
                  <p className="text-xs text-[var(--mg-text-muted)]">
                    No tasks yet. Execute the plan to generate tasks.
                  </p>
                )}
                {tasksQuery.data && tasksQuery.data.length > 0 && (
                  <div className="overflow-hidden rounded-xl border border-[var(--mg-border)]">
                    <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                      <thead className="bg-[var(--mg-surface-hover)]">
                        <tr>
                          <th className="px-4 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Symbol
                          </th>
                          <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Target
                          </th>
                          <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Executed
                          </th>
                          <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Status
                          </th>
                          <th className="px-4 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Actions
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                        {tasksQuery.data.map((task) => (
                          <React.Fragment key={task.taskId}>
                            <tr
                              className={`hover:bg-[var(--mg-surface-hover)] transition-colors cursor-pointer ${
                                expandedTask === task.taskId
                                  ? "bg-[var(--mg-surface-hover)]"
                                  : ""
                              }`}
                              onClick={() =>
                                setExpandedTask(
                                  expandedTask === task.taskId
                                    ? null
                                    : task.taskId,
                                )
                              }
                            >
                              <td className="px-4 py-3 text-xs font-bold text-[var(--mg-text-primary)]">
                                {task.symbol}
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                                {task.targetQuantity.toLocaleString()}
                                {task.targetPrice != null && (
                                  <div className="text-[10px] text-[var(--mg-text-muted)]">
                                    @ {task.targetPrice.toLocaleString()}
                                  </div>
                                )}
                              </td>
                              <td className="px-4 py-3 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                                {task.executedQuantity.toLocaleString()}
                              </td>
                              <td className="px-4 py-3 text-right">
                                <span
                                  className={`mg-badge ${formatTaskStatusBadge(task.status)}`}
                                >
                                  {task.status}
                                </span>
                              </td>
                              <td className="px-4 py-3 text-right">
                                <div className="flex items-center justify-end gap-1">
                                  {task.status === "Failed" && (
                                    <button
                                      className="p-1.5 rounded-lg hover:bg-[var(--mg-surface-hover)] transition-colors disabled:opacity-30"
                                      disabled={retryTaskMutation.isPending}
                                      title="Retry task"
                                      onClick={(e) => {
                                        e.stopPropagation();
                                        retryTaskMutation.mutate(task.taskId);
                                      }}
                                    >
                                      <RefreshCw className="w-3.5 h-3.5 text-sky-400" />
                                    </button>
                                  )}
                                  {[
                                    "Pending",
                                    "GeneratingOrders",
                                    "OrdersCreated",
                                    "Executing",
                                  ].includes(task.status) && (
                                    <button
                                      className="p-1.5 rounded-lg hover:bg-[var(--mg-surface-hover)] transition-colors disabled:opacity-30"
                                      title="Cancel task"
                                      onClick={(e) => {
                                        e.stopPropagation();
                                        const reason =
                                          window.prompt("Cancel reason") ?? "";
                                        if (!reason) return;
                                        cancelTaskMutation.mutate({
                                          taskId: task.taskId,
                                          reason,
                                        });
                                      }}
                                    >
                                      <AlertCircle className="w-3.5 h-3.5 text-rose-400" />
                                    </button>
                                  )}
                                </div>
                              </td>
                            </tr>
                            {expandedTask === task.taskId && (
                              <tr>
                                <td
                                  colSpan={5}
                                  className="px-4 py-3 bg-[var(--mg-bg-subtle)]"
                                >
                                  <div className="grid grid-cols-3 gap-4 text-[10px]">
                                    <div>
                                      <span className="text-[var(--mg-text-muted)]">
                                        Orders:{" "}
                                      </span>
                                      <span className="text-[var(--mg-text-primary)] font-bold">
                                        {task.completedOrderCount}/
                                        {task.generatedOrderCount}
                                      </span>
                                    </div>
                                    <div>
                                      <span className="text-[var(--mg-text-muted)]">
                                        Avg price:{" "}
                                      </span>
                                      <span className="text-[var(--mg-text-primary)] font-bold">
                                        {task.averageExecutionPrice?.toLocaleString() ??
                                          "—"}
                                      </span>
                                    </div>
                                    <div>
                                      <span className="text-[var(--mg-text-muted)]">
                                        Retries:{" "}
                                      </span>
                                      <span className="text-[var(--mg-text-primary)] font-bold">
                                        {task.retryCount}
                                      </span>
                                    </div>
                                    {task.errorMessage && (
                                      <div className="col-span-3 mt-1 p-2 rounded-lg bg-rose-500/10 border border-rose-500/20">
                                        <span className="text-rose-400">
                                          {task.errorMessage}
                                        </span>
                                      </div>
                                    )}
                                    {task.notes && (
                                      <div className="col-span-3 mt-1">
                                        <span className="text-[var(--mg-text-muted)]">
                                          Notes:{" "}
                                        </span>
                                        <span className="text-[var(--mg-text-secondary)]">
                                          {task.notes}
                                        </span>
                                      </div>
                                    )}
                                    {task.completedAt && (
                                      <div className="col-span-3 mt-1">
                                        <span className="text-[var(--mg-text-muted)]">
                                          Completed:{" "}
                                        </span>
                                        <span className="text-[var(--mg-text-primary)]">
                                          {new Date(
                                            task.completedAt,
                                          ).toLocaleString()}
                                        </span>
                                      </div>
                                    )}
                                  </div>
                                </td>
                              </tr>
                            )}
                          </React.Fragment>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            )}

            {/* Tax Lots Section */}
            {selectedPlan &&
              taxLotsQuery.data &&
              taxLotsQuery.data.length > 0 && (
                <div className="mg-card">
                  <div className="flex items-center gap-2 mb-4">
                    <History className="w-4 h-4 text-[var(--mg-text-muted)]" />
                    <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                      Tax Lots ({taxLotsQuery.data.length})
                    </h3>
                  </div>
                  <div className="overflow-hidden rounded-xl border border-[var(--mg-border)] max-h-64 overflow-y-auto">
                    <table className="min-w-full divide-y divide-[var(--mg-border-ghost)]">
                      <thead className="bg-[var(--mg-surface-hover)] sticky top-0">
                        <tr>
                          <th className="px-3 py-2 text-left text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Symbol
                          </th>
                          <th className="px-3 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Available
                          </th>
                          <th className="px-3 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Cost/Unit
                          </th>
                          <th className="px-3 py-2 text-right text-[10px] font-bold uppercase tracking-[0.12em] text-[var(--mg-text-muted)]">
                            Days
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[var(--mg-border-ghost)] bg-transparent">
                        {taxLotsQuery.data.map((lot) => (
                          <tr
                            key={lot.lotId}
                            className="hover:bg-[var(--mg-surface-hover)] transition-colors"
                          >
                            <td className="px-3 py-2.5 text-xs font-bold text-[var(--mg-text-primary)]">
                              {lot.symbol}
                            </td>
                            <td className="px-3 py-2.5 text-right text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                              {lot.availableQuantity.toLocaleString()}
                            </td>
                            <td className="px-3 py-2.5 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                              {lot.costPerUnit.toLocaleString(undefined, {
                                maximumFractionDigits: 2,
                              })}
                            </td>
                            <td className="px-3 py-2.5 text-right text-xs font-bold text-[var(--mg-text-secondary)] mg-data">
                              {lot.holdingDays}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}

            {/* Strategies Info */}
            {strategiesQuery.data && strategiesQuery.data.length > 0 && (
              <div className="mg-card">
                <div className="flex items-center gap-2 mb-3">
                  <BarChart3 className="w-4 h-4 text-[var(--mg-text-muted)]" />
                  <h3 className="text-sm font-bold text-[var(--mg-text-primary)] tracking-tight">
                    Tax Lot Strategies
                  </h3>
                </div>
                <div className="space-y-2">
                  {strategiesQuery.data.map((s) => (
                    <div
                      key={s.strategy}
                      className="p-2.5 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)]"
                    >
                      <div className="flex items-center justify-between">
                        <span className="text-xs font-bold text-[var(--mg-text-primary)]">
                          {s.displayName}
                        </span>
                        <span className="text-[10px] mg-badge mg-badge-accent">
                          {s.strategy}
                        </span>
                      </div>
                      <p className="text-[10px] text-[var(--mg-text-secondary)] mt-1">
                        {s.description}
                      </p>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Create Plan Modal */}
      {isCreateOpen && (
        <CreateLiquidationPlanModal
          isLoading={createMutation.isPending}
          errorMessage={createMutation.error ? "Failed to create plan." : null}
          onClose={() => setIsCreateOpen(false)}
          onSubmit={(payload) => createMutation.mutate(payload)}
        />
      )}

      {/* Assign Tax Lots Modal */}
      {isAssignTaxLotsOpen && selectedPlan && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
          <div
            className="absolute inset-0 mg-overlay-scrim"
            onClick={() => setIsAssignTaxLotsOpen(false)}
          />
          <div className="relative w-full max-w-md mg-card border border-[var(--mg-border)] shadow-2xl">
            <div className="flex items-start justify-between gap-4 mb-5">
              <div>
                <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
                  Assign Tax Lots
                </h3>
                <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
                  Assign tax lots to a specific symbol for this plan.
                </p>
              </div>
              <button
                className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
                onClick={() => setIsAssignTaxLotsOpen(false)}
              >
                Close
              </button>
            </div>

            <div className="space-y-4">
              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  Symbol
                </label>
                <input
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={assignSymbol}
                  onChange={(e) => setAssignSymbol(e.target.value)}
                  placeholder="AAPL"
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  Quantity
                </label>
                <input
                  type="number"
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={assignQuantity || ""}
                  onChange={(e) => setAssignQuantity(Number(e.target.value))}
                  min={0}
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                  Strategy (optional)
                </label>
                <select
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={assignStrategy}
                  onChange={(e) =>
                    setAssignStrategy(
                      e.target.value as TaxLotSelectionStrategy | "",
                    )
                  }
                >
                  <option value="">Default (plan strategy)</option>
                  {STRATEGY_OPTIONS.map((s) => (
                    <option key={s} value={s}>
                      {formatStrategy(s)}
                    </option>
                  ))}
                </select>
              </div>

              {assignTaxLotsMutation.error && (
                <p className="text-xs text-rose-400 font-medium">
                  Failed to assign tax lots.
                </p>
              )}

              <div className="flex items-center justify-end gap-3 pt-2">
                <button
                  className="mg-button h-10 px-4 text-sm font-bold"
                  onClick={() => setIsAssignTaxLotsOpen(false)}
                  disabled={assignTaxLotsMutation.isPending}
                >
                  Cancel
                </button>
                <button
                  className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
                  disabled={
                    !assignSymbol ||
                    assignQuantity <= 0 ||
                    assignTaxLotsMutation.isPending
                  }
                  onClick={() => assignTaxLotsMutation.mutate()}
                >
                  {assignTaxLotsMutation.isPending ? "Assigning..." : "Assign"}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Create Bulk Orders Modal */}
      {isCreateBulkOrdersOpen && selectedPlan && (
        <CreateBulkOrdersModal
          tasks={tasksQuery.data ?? []}
          isLoading={createBulkOrdersMutation.isPending}
          errorMessage={
            createBulkOrdersMutation.error ? "Failed to create orders." : null
          }
          onClose={() => setIsCreateBulkOrdersOpen(false)}
          onSubmit={(taskIds) => createBulkOrdersMutation.mutate({ taskIds })}
        />
      )}
    </section>
  );
}

// ──────────────────────────────────────────────
// Create Plan Modal
// ──────────────────────────────────────────────

function CreateLiquidationPlanModal(props: {
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (payload: {
    portfolioId: string;
    name: string;
    liquidationType: LiquidationType;
    targetPercentage?: number | null;
    targetAmount?: number | null;
    targetCompletionDate?: string | null;
    taxLotStrategy?: TaxLotSelectionStrategy;
    allowPartialExecution?: boolean;
    notes?: string | null;
  }) => void;
}) {
  const [portfolioId, setPortfolioId] = React.useState("");
  const [name, setName] = React.useState("");
  const [liquidationType, setLiquidationType] =
    React.useState<LiquidationType>("PartialDivestment");
  const [targetType, setTargetType] = React.useState<"percentage" | "amount">(
    "percentage",
  );
  const [targetPercentage, setTargetPercentage] = React.useState<number | "">(
    "",
  );
  const [targetAmount, setTargetAmount] = React.useState<number | "">("");
  const [taxLotStrategy, setTaxLotStrategy] =
    React.useState<TaxLotSelectionStrategy>("FIFO");
  const [allowPartialExecution, setAllowPartialExecution] =
    React.useState(true);
  const [targetCompletionDate, setTargetCompletionDate] = React.useState("");
  const [notes, setNotes] = React.useState("");

  const canSubmit =
    portfolioId.trim().length > 0 &&
    name.trim().length > 0 &&
    (targetType === "percentage"
      ? targetPercentage !== "" && Number(targetPercentage) > 0
      : targetAmount !== "" && Number(targetAmount) > 0);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-lg mg-card border border-[var(--mg-border)] shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              New liquidation plan
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              Create a divestment or asset liquidation plan with tax lot
              strategy.
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            Close
          </button>
        </div>

        <div className="space-y-4">
          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Portfolio ID *
            </label>
            <input
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={portfolioId}
              onChange={(e) => setPortfolioId(e.target.value)}
              placeholder="portfolio-guid"
            />
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Plan name *
            </label>
            <input
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Q2 Tech Rebalancing"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Liquidation type
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={liquidationType}
                onChange={(e) =>
                  setLiquidationType(e.target.value as LiquidationType)
                }
              >
                {LIQUIDATION_TYPE_OPTIONS.map((t) => (
                  <option key={t} value={t}>
                    {formatLiquidationType(t)}
                  </option>
                ))}
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Tax lot strategy
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={taxLotStrategy}
                onChange={(e) =>
                  setTaxLotStrategy(e.target.value as TaxLotSelectionStrategy)
                }
              >
                {STRATEGY_OPTIONS.map((s) => (
                  <option key={s} value={s}>
                    {formatStrategy(s)}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                Target type
              </label>
              <select
                className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                value={targetType}
                onChange={(e) =>
                  setTargetType(e.target.value as "percentage" | "amount")
                }
              >
                <option value="percentage">Percentage</option>
                <option value="amount">Amount (currency)</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {targetType === "percentage" ? "Target %" : "Target amount"}
              </label>
              {targetType === "percentage" ? (
                <input
                  type="number"
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={
                    targetPercentage === "" ? "" : String(targetPercentage)
                  }
                  onChange={(e) => {
                    const val =
                      e.target.value === "" ? "" : Number(e.target.value);
                    setTargetPercentage(val);
                  }}
                  min={0}
                />
              ) : (
                <MoneyInput
                  className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
                  value={targetAmount === "" ? "" : targetAmount}
                  onChange={(raw) => {
                    setTargetAmount(raw === "" ? "" : Number(raw));
                  }}
                />
              )}
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Target completion date (optional)
            </label>
            <input
              type="date"
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={targetCompletionDate}
              onChange={(e) => setTargetCompletionDate(e.target.value)}
            />
          </div>

          <div className="flex items-center gap-2">
            <input
              type="checkbox"
              id="allowPartial"
              className="w-4 h-4 rounded border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] accent-[var(--mg-accent-start)]"
              checked={allowPartialExecution}
              onChange={(e) => setAllowPartialExecution(e.target.checked)}
            />
            <label
              htmlFor="allowPartial"
              className="text-xs text-[var(--mg-text-secondary)]"
            >
              Allow partial execution
            </label>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              Notes (optional)
            </label>
            <textarea
              className="min-h-20 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Reason for liquidation, special instructions, etc."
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
              Cancel
            </button>
            <button
              className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
              disabled={!canSubmit || props.isLoading}
              onClick={() =>
                props.onSubmit({
                  portfolioId,
                  name,
                  liquidationType,
                  targetPercentage:
                    targetType === "percentage"
                      ? targetPercentage === ""
                        ? null
                        : Number(targetPercentage)
                      : null,
                  targetAmount:
                    targetType === "amount"
                      ? targetAmount === ""
                        ? null
                        : Number(targetAmount)
                      : null,
                  targetCompletionDate: targetCompletionDate || null,
                  taxLotStrategy,
                  allowPartialExecution,
                  notes: notes.trim() ? notes : null,
                })
              }
            >
              {props.isLoading ? "Creating..." : "Create plan"}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}

// ──────────────────────────────────────────────
// Create Bulk Orders Modal
// ──────────────────────────────────────────────

function CreateBulkOrdersModal(props: {
  tasks: LiquidationTask[];
  isLoading: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onSubmit: (taskIds: string[]) => void;
}) {
  const [selectedTaskIds, setSelectedTaskIds] = React.useState<string[]>([]);

  const pendingTasks = props.tasks.filter(
    (t) => t.status === "Pending" || t.status === "OrdersCreated",
  );

  const toggleTask = (taskId: string) => {
    setSelectedTaskIds((prev) =>
      prev.includes(taskId)
        ? prev.filter((id) => id !== taskId)
        : [...prev, taskId],
    );
  };

  const selectAll = () => {
    if (selectedTaskIds.length === pendingTasks.length) {
      setSelectedTaskIds([]);
    } else {
      setSelectedTaskIds(pendingTasks.map((t) => t.taskId));
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div className="absolute inset-0 mg-overlay-scrim" onClick={props.onClose} />
      <div className="relative w-full max-w-md mg-card border border-[var(--mg-border)] shadow-2xl">
        <div className="flex items-start justify-between gap-4 mb-5">
          <div>
            <h3 className="text-lg font-bold text-[var(--mg-text-primary)] tracking-tight">
              Create bulk orders
            </h3>
            <p className="text-xs text-[var(--mg-text-secondary)] mt-1">
              Select tasks to generate sell orders for the chosen venue.
            </p>
          </div>
          <button
            className="text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors text-sm font-bold"
            onClick={props.onClose}
          >
            Close
          </button>
        </div>

        <div className="space-y-4">
          {pendingTasks.length === 0 && (
            <p className="text-xs text-[var(--mg-text-muted)]">
              No pending tasks available for order creation.
            </p>
          )}

          {pendingTasks.length > 0 && (
            <>
              <div className="flex items-center gap-2">
                <input
                  type="checkbox"
                  id="selectAll"
                  className="w-4 h-4 rounded border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] accent-[var(--mg-accent-start)]"
                  checked={selectedTaskIds.length === pendingTasks.length}
                  onChange={selectAll}
                />
                <label
                  htmlFor="selectAll"
                  className="text-xs font-bold text-[var(--mg-text-primary)]"
                >
                  Select all ({pendingTasks.length} tasks)
                </label>
              </div>

              <div className="max-h-60 overflow-y-auto space-y-2">
                {pendingTasks.map((task) => (
                  <label
                    key={task.taskId}
                    className="flex items-center gap-3 p-3 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] cursor-pointer hover:bg-[var(--mg-surface-hover)] transition-colors"
                  >
                    <input
                      type="checkbox"
                      className="w-4 h-4 rounded border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] accent-[var(--mg-accent-start)]"
                      checked={selectedTaskIds.includes(task.taskId)}
                      onChange={() => toggleTask(task.taskId)}
                    />
                    <div className="flex-1 flex items-center justify-between">
                      <div>
                        <span className="text-xs font-bold text-[var(--mg-text-primary)]">
                          {task.symbol}
                        </span>
                        <span className="text-[10px] text-[var(--mg-text-muted)] ml-2">
                          qty: {task.targetQuantity.toLocaleString()}
                        </span>
                      </div>
                      <span
                        className={`mg-badge ${formatTaskStatusBadge(task.status)}`}
                      >
                        {task.status}
                      </span>
                    </div>
                  </label>
                ))}
              </div>
            </>
          )}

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
              Cancel
            </button>
            <button
              className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
              disabled={selectedTaskIds.length === 0 || props.isLoading}
              onClick={() => props.onSubmit(selectedTaskIds)}
            >
              {props.isLoading
                ? "Creating..."
                : `Create orders (${selectedTaskIds.length})`}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
