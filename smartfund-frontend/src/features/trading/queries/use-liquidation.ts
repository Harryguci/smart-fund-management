"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  getLiquidationPlans,
  getLiquidationPlan,
  getLiquidationPlanTasks,
  getLiquidationPlanTaxLots,
  getTaskTaxLotAssignments,
  getBulkOrderBatch,
  getLiquidationProgress,
  getTaxLotStrategies,
  createLiquidationPlan,
  updateLiquidationPlan,
  submitLiquidationPlan,
  approveLiquidationPlan,
  rejectLiquidationPlan,
  executeLiquidationPlan,
  cancelLiquidationPlan,
  deleteLiquidationPlan,
  retryLiquidationTask,
  cancelLiquidationTask,
  assignTaxLots,
  createBulkOrders,
  createTaxLot,
  updateTaxLot,
  releaseTaxLotAssignment,
  getLiquidationTasksByStatus,
} from "@/lib/api/admin/trading";
import type {
  LiquidationPlan,
  LiquidationPlanFilters,
  LiquidationTask,
  TaxLot,
  TaxLotAssignment,
  BulkOrderBatch,
  LiquidationProgress,
  TaxLotStrategyInfo,
  CreateLiquidationPlanRequest,
  UpdateLiquidationPlanRequest,
  SubmitLiquidationPlanRequest,
  ApproveLiquidationPlanRequest,
  RejectLiquidationPlanRequest,
  ExecuteLiquidationPlanRequest,
  CancelLiquidationPlanRequest,
  CreateTaxLotRequest,
  UpdateTaxLotRequest,
  AssignTaxLotsRequest,
  CreateBulkOrdersRequest,
  RetryLiquidationTaskRequest,
  CancelLiquidationTaskRequest,
  LiquidationTaskStatus,
  AssignTaxLotsResponse,
} from "@/lib/api/admin/types";

// ── Query Hooks ──────────────────────────────────

export function useLiquidationPlans(filters: LiquidationPlanFilters = {}) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<LiquidationPlan[]>({
    queryKey: ["admin", "trading", "liquidation", "plans", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getLiquidationPlans(accessToken ?? "", filters),
  });
}

export function useLiquidationPlan(planId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<LiquidationPlan>({
    queryKey: ["admin", "trading", "liquidation", "plans", planId],
    enabled: Boolean(accessToken) && Boolean(planId),
    queryFn: () => getLiquidationPlan(accessToken ?? "", planId ?? ""),
  });
}

export function useLiquidationPlanTasks(planId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<LiquidationTask[]>({
    queryKey: ["admin", "trading", "liquidation", "plans", planId, "tasks"],
    enabled: Boolean(accessToken) && Boolean(planId),
    queryFn: () => getLiquidationPlanTasks(accessToken ?? "", planId ?? ""),
  });
}

export function useLiquidationPlanTaxLots(planId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TaxLot[]>({
    queryKey: ["admin", "trading", "liquidation", "plans", planId, "tax-lots"],
    enabled: Boolean(accessToken) && Boolean(planId),
    queryFn: () => getLiquidationPlanTaxLots(accessToken ?? "", planId ?? ""),
  });
}

export function useTaskTaxLotAssignments(taskId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TaxLotAssignment[]>({
    queryKey: ["admin", "trading", "liquidation", "tasks", taskId, "assignments"],
    enabled: Boolean(accessToken) && Boolean(taskId),
    queryFn: () => getTaskTaxLotAssignments(accessToken ?? "", taskId ?? ""),
  });
}

export function useBulkOrderBatch(batchId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<BulkOrderBatch>({
    queryKey: ["admin", "trading", "liquidation", "bulk-orders", batchId],
    enabled: Boolean(accessToken) && Boolean(batchId),
    queryFn: () => getBulkOrderBatch(accessToken ?? "", batchId ?? ""),
  });
}

export function useLiquidationProgress(planId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<LiquidationProgress>({
    queryKey: ["admin", "trading", "liquidation", "plans", planId, "progress"],
    enabled: Boolean(accessToken) && Boolean(planId),
    queryFn: () => getLiquidationProgress(accessToken ?? "", planId ?? ""),
  });
}

export function useTaxLotStrategies() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TaxLotStrategyInfo[]>({
    queryKey: ["admin", "trading", "liquidation", "tax-lot-strategies"],
    enabled: Boolean(accessToken),
    queryFn: () => getTaxLotStrategies(accessToken ?? ""),
  });
}

// ── Mutation Hooks ───────────────────────────────

function useInvalidateLiquidation() {
  const queryClient = useQueryClient();
  return () => {
    queryClient.invalidateQueries({
      queryKey: ["admin", "trading", "liquidation"],
    });
  };
}

export function useCreateLiquidationPlanMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (payload: CreateLiquidationPlanRequest) =>
      createLiquidationPlan(accessToken ?? "", payload),
    onSuccess: invalidate,
  });
}

export function useUpdateLiquidationPlanMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: ({ planId, ...payload }: UpdateLiquidationPlanRequest & { planId: string }) =>
      updateLiquidationPlan(accessToken ?? "", planId, payload),
    onSuccess: invalidate,
  });
}

export function useDeleteLiquidationPlanMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (planId: string) =>
      deleteLiquidationPlan(accessToken ?? "", planId),
    onSuccess: invalidate,
  });
}

export function useLiquidationPlanTransitionMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (action: {
      type: "submit" | "approve" | "reject" | "execute" | "cancel";
      planId: string;
      reason?: string | null;
      notes?: string | null;
    }) => {
      const token = accessToken ?? "";
      switch (action.type) {
        case "submit":
          return submitLiquidationPlan(token, action.planId, action.notes ? { notes: action.notes } : undefined);
        case "approve":
          return approveLiquidationPlan(token, action.planId, action.notes ? { notes: action.notes } : undefined);
        case "reject":
          return rejectLiquidationPlan(token, action.planId, { reason: action.reason ?? "" });
        case "execute":
          return executeLiquidationPlan(token, action.planId, action.notes ? { notes: action.notes } : undefined);
        case "cancel":
          return cancelLiquidationPlan(token, action.planId, { reason: action.reason ?? "" });
      }
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ["admin", "trading", "liquidation"] });
      if (data?.planId) {
        queryClient.invalidateQueries({ queryKey: ["admin", "trading", "liquidation", "plans", data.planId] });
      }
    },
  });
}

export function useAssignTaxLotsMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (payload: AssignTaxLotsRequest) =>
      assignTaxLots(accessToken ?? "", payload.planId, payload),
    onSuccess: invalidate,
  });
}

export function useCreateBulkOrdersMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (payload: CreateBulkOrdersRequest) =>
      createBulkOrders(accessToken ?? "", payload.planId, payload),
    onSuccess: invalidate,
  });
}

export function useRetryLiquidationTaskMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: ({ taskId, ...payload }: { taskId: string } & RetryLiquidationTaskRequest) =>
      retryLiquidationTask(accessToken ?? "", taskId, payload),
    onSuccess: invalidate,
  });
}

export function useCancelLiquidationTaskMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: ({ taskId, reason }: { taskId: string; reason: string }) =>
      cancelLiquidationTask(accessToken ?? "", taskId, { reason }),
    onSuccess: invalidate,
  });
}

export function useCreateTaxLotMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (payload: CreateTaxLotRequest) =>
      createTaxLot(accessToken ?? "", payload),
    onSuccess: invalidate,
  });
}

export function useUpdateTaxLotMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: ({ lotId, ...payload }: UpdateTaxLotRequest & { lotId: string }) =>
      updateTaxLot(accessToken ?? "", lotId, payload),
    onSuccess: invalidate,
  });
}

export function useReleaseTaxLotAssignmentMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const invalidate = useInvalidateLiquidation();

  return useMutation({
    mutationFn: (assignmentId: string) =>
      releaseTaxLotAssignment(accessToken ?? "", assignmentId),
    onSuccess: invalidate,
  });
}
