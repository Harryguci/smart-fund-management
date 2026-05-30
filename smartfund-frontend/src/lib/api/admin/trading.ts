import { ApiError } from "@/lib/api/errors";
import { apiRequest } from "@/lib/api/http";
import type {
  PortfolioValuationPreview,
  TradingCashBalance,
  TradingExecution,
  TradingMoneyFlow,
  TradingOrder,
  TradingOrderHistoryEntry,
  TradingPortfolio,
  TradingPosition,
  AssetClass,
} from "@/lib/api/admin/types";

export type TradingOrdersFilters = {
  portfolioId?: string;
  status?: string;
  symbol?: string;
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
};

export async function getTradingPortfolios(accessToken: string, params: { fundId?: string } = {}): Promise<TradingPortfolio[]> {
  const query = new URLSearchParams();
  if (params.fundId) query.set("fundId", params.fundId);
  const suffix = query.size ? `?${query.toString()}` : "";
  return apiRequest<TradingPortfolio[]>(`/api/admin/trading/portfolios${suffix}`, { accessToken });
}

export async function getTradingOrders(accessToken: string, filters: TradingOrdersFilters = {}): Promise<TradingOrder[]> {
  const params = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => {
    if (value == null || value === "") return;
    params.set(key, String(value));
  });

  const suffix = params.size ? `?${params.toString()}` : "";
  return apiRequest<TradingOrder[]>(`/api/admin/trading/orders${suffix}`, { accessToken });
}

export async function getTradingOrder(accessToken: string, orderId: string): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}`, { accessToken });
}

export async function getTradingOrderHistory(accessToken: string, orderId: string): Promise<TradingOrderHistoryEntry[]> {
  return apiRequest<TradingOrderHistoryEntry[]>(`/api/admin/trading/orders/${orderId}/history`, { accessToken });
}

export type CreateTradingOrderRequest = {
  portfolioId: string;
  side: "Buy" | "Sell";
  symbol: string;
  assetClass: AssetClass;
  orderType: "Market" | "Limit" | "Stop" | "StopLimit" | "TrailingStop";
  quantity: number;
  limitPrice?: number | null;
  notes?: string | null;
  // Phase 4: Enhanced Order Types
  timeInForce?: string | null;
  stopPrice?: number | null;
  trailingStopPercent?: number | null;
  settlementDate?: string | null;
};


export async function createTradingOrder(accessToken: string, payload: CreateTradingOrderRequest): Promise<TradingOrder> {
  return apiRequest<TradingOrder>("/api/admin/trading/orders", {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function submitTradingOrder(accessToken: string, orderId: string): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}/submit`, {
    accessToken,
    method: "POST",
  });
}

export async function approveTradingOrder(accessToken: string, orderId: string): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}/approve`, {
    accessToken,
    method: "POST",
  });
}

export async function rejectTradingOrder(accessToken: string, orderId: string, reason?: string | null): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}/reject`, {
    accessToken,
    method: "POST",
    body: JSON.stringify({ reason: reason ?? null }),
  });
}

export async function cancelTradingOrder(accessToken: string, orderId: string, reason?: string | null): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}/cancel`, {
    accessToken,
    method: "POST",
    body: JSON.stringify({ reason: reason ?? null }),
  });
}

export async function getTradingExecutions(accessToken: string, orderId: string): Promise<TradingExecution[]> {
  return apiRequest<TradingExecution[]>(`/api/admin/trading/orders/${orderId}/executions`, { accessToken });
}

export async function recordTradingExecution(
  accessToken: string,
  orderId: string,
  payload: { executedQty: number; executedPrice: number; executedAt: string; venue?: string | null },
): Promise<TradingExecution> {
  return apiRequest<TradingExecution>(`/api/admin/trading/orders/${orderId}/executions`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function getTradingPositions(accessToken: string, portfolioId: string): Promise<TradingPosition[]> {
  return apiRequest<TradingPosition[]>(`/api/admin/trading/portfolios/${portfolioId}/positions`, { accessToken });
}

export async function getTradingCashBalance(
  accessToken: string,
  portfolioId: string,
  options: { currency?: string } = {},
): Promise<TradingCashBalance> {
  try {
    return await apiRequest<TradingCashBalance>(
      `/api/admin/trading/portfolios/${portfolioId}/cash-balance`,
      { accessToken },
    );
  } catch (error) {
    // No ledger row yet (or older TradingService builds) — treat as zero cash.
    if (error instanceof ApiError && error.status === 404) {
      return {
        portfolioId,
        currency: options.currency ?? "USD",
        balance: 0,
        updatedAt: new Date().toISOString(),
      };
    }
    throw error;
  }
}

export type TradingMoneyFlowFilters = {
  from?: string;
  to?: string;
  entryType?: string;
  limit?: number;
};

export async function getTradingMoneyFlows(
  accessToken: string,
  portfolioId: string,
  filters: TradingMoneyFlowFilters = {},
): Promise<TradingMoneyFlow[]> {
  const params = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => {
    if (value == null || value === "") return;
    params.set(key, String(value));
  });

  const suffix = params.size ? `?${params.toString()}` : "";
  return apiRequest<TradingMoneyFlow[]>(
    `/api/admin/trading/portfolios/${portfolioId}/money-flows${suffix}`,
    { accessToken },
  );
}

export type CreateTradingMoneyFlowRequest = {
  entryType: "CapitalContribution" | "CapitalWithdrawal";
  amount: number;
  currency?: string | null;
  occurredAt: string;
  source?: string | null;
  reason?: string | null;
  notes?: string | null;
};

export async function createTradingMoneyFlow(
  accessToken: string,
  portfolioId: string,
  payload: CreateTradingMoneyFlowRequest,
): Promise<TradingMoneyFlow> {
  return apiRequest<TradingMoneyFlow>(`/api/admin/trading/portfolios/${portfolioId}/money-flows`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function previewTradingPortfolioValuation(accessToken: string, portfolioId: string): Promise<PortfolioValuationPreview> {
  return apiRequest<PortfolioValuationPreview>(`/api/admin/trading/portfolios/${portfolioId}/valuation/preview`, {
    accessToken,
    method: "POST",
  });
}

// ──────────────────────────────────────────────
// Phase 4: Enhanced Order Types & Settlement
// ──────────────────────────────────────────────

// ── Order Amendments ────────────────────────────

export type AmendOrderRequest = {
  newQuantity?: number | null;
  newLimitPrice?: number | null;
  newStopPrice?: number | null;
  newTimeInForce?: string | null;
  newTrailingStopPercent?: number | null;
  reason?: string | null;
};

export async function amendTradingOrder(
  accessToken: string,
  orderId: string,
  payload: AmendOrderRequest,
): Promise<TradingOrder> {
  return apiRequest<TradingOrder>(`/api/admin/trading/orders/${orderId}/amend`, {
    accessToken,
    method: "PATCH",
    body: JSON.stringify(payload),
  });
}

export async function getTradingOrderAmendments(
  accessToken: string,
  orderId: string,
): Promise<import("@/lib/api/admin/types").AmendmentDto[]> {
  return apiRequest<import("@/lib/api/admin/types").AmendmentDto[]>(
    `/api/admin/trading/orders/${orderId}/amendments`,
    { accessToken },
  );
}

// ── Commissions ───────────────────────────────

export type AddCommissionRequest = {
  commissionType: string;
  amount: number;
  currency?: string;
  executionId?: string | null;
  description?: string | null;
};

export async function addTradingOrderCommission(
  accessToken: string,
  orderId: string,
  payload: AddCommissionRequest,
): Promise<import("@/lib/api/admin/types").OrderCommissionDto> {
  return apiRequest<import("@/lib/api/admin/types").OrderCommissionDto>(
    `/api/admin/trading/orders/${orderId}/commissions`,
    {
      accessToken,
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function getTradingOrderCommissions(
  accessToken: string,
  orderId: string,
): Promise<import("@/lib/api/admin/types").OrderCommissionDto[]> {
  return apiRequest<import("@/lib/api/admin/types").OrderCommissionDto[]>(
    `/api/admin/trading/orders/${orderId}/commissions`,
    { accessToken },
  );
}

// ── Settlement Batches ───────────────────────

export type CreateSettlementBatchRequest = {
  batchType: string;
  settlementDate: string;
  currency?: string;
  notes?: string | null;
};

export type AddSettlementItemRequest = {
  orderId: string;
  settlementAmount: number;
  currency?: string;
  direction: string;
};

export type UpdateSettlementItemStatusRequest = {
  status: string;
  failureReason?: string | null;
};

export type UpdateSettlementBatchStatusRequest = {
  status: string;
  notes?: string | null;
};

export async function createSettlementBatch(
  accessToken: string,
  payload: CreateSettlementBatchRequest,
): Promise<import("@/lib/api/admin/types").SettlementBatchDto> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchDto>("/api/admin/trading/settlement-batches", {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function getSettlementBatches(
  accessToken: string,
): Promise<import("@/lib/api/admin/types").SettlementBatchDto[]> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchDto[]>(
    "/api/admin/trading/settlement-batches",
    { accessToken },
  );
}

export async function getSettlementBatch(
  accessToken: string,
  batchId: string,
): Promise<import("@/lib/api/admin/types").SettlementBatchDto> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchDto>(
    `/api/admin/trading/settlement-batches/${batchId}`,
    { accessToken },
  );
}

export async function updateSettlementBatchStatus(
  accessToken: string,
  batchId: string,
  payload: UpdateSettlementBatchStatusRequest,
): Promise<import("@/lib/api/admin/types").SettlementBatchDto> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchDto>(
    `/api/admin/trading/settlement-batches/${batchId}/status`,
    {
      accessToken,
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function addSettlementBatchItem(
  accessToken: string,
  batchId: string,
  payload: AddSettlementItemRequest,
): Promise<import("@/lib/api/admin/types").SettlementBatchItemDto> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchItemDto>(
    `/api/admin/trading/settlement-batches/${batchId}/items`,
    {
      accessToken,
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function getSettlementBatchItems(
  accessToken: string,
  batchId: string,
): Promise<import("@/lib/api/admin/types").SettlementBatchItemDto[]> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchItemDto[]>(
    `/api/admin/trading/settlement-batches/${batchId}/items`,
    { accessToken },
  );
}

export async function updateSettlementBatchItemStatus(
  accessToken: string,
  itemId: string,
  payload: UpdateSettlementItemStatusRequest,
): Promise<import("@/lib/api/admin/types").SettlementBatchItemDto> {
  return apiRequest<import("@/lib/api/admin/types").SettlementBatchItemDto>(
    `/api/admin/trading/settlement-batches/items/${itemId}/status`,
    {
      accessToken,
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

// ── Expired TIF & Unsettled Orders ─────────────

export async function cancelExpiredTifOrders(
  accessToken: string,
): Promise<{ cancelledCount: number }> {
  return apiRequest<{ cancelledCount: number }>("/api/admin/trading/orders/cancel-expired-tif", {
    accessToken,
    method: "POST",
  });
}

export async function getUnsettledOrders(
  accessToken: string,
): Promise<TradingOrder[]> {
  return apiRequest<TradingOrder[]>("/api/admin/trading/orders/unsettled", { accessToken });
}

// ──────────────────────────────────────────────

// Liquidation Management (Phase 3.3)
// ──────────────────────────────────────────────

const LIQUIDATION_BASE = "/api/admin/trading/liquidation";

// ── Plans CRUD ─────────────────────────────────

export async function createLiquidationPlan(
  accessToken: string,
  payload: import("@/lib/api/admin/types").CreateLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function getLiquidationPlans(
  accessToken: string,
  filters: import("@/lib/api/admin/types").LiquidationPlanFilters = {},
): Promise<import("@/lib/api/admin/types").LiquidationPlan[]> {
  const params = new URLSearchParams();
  if (filters.portfolioId) params.set("portfolioId", filters.portfolioId);
  if (filters.status) params.set("status", filters.status);
  if (filters.liquidationType) params.set("liquidationType", filters.liquidationType);
  if (filters.createdBy) params.set("createdBy", filters.createdBy);
  if (filters.fromDate) params.set("fromDate", filters.fromDate);
  if (filters.toDate) params.set("toDate", filters.toDate);
  if (filters.page != null) params.set("page", String(filters.page));
  if (filters.pageSize != null) params.set("pageSize", String(filters.pageSize));
  const suffix = params.size ? `?${params.toString()}` : "";
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan[]>(`${LIQUIDATION_BASE}/plans${suffix}`, { accessToken });
}

export async function getLiquidationPlan(accessToken: string, planId: string): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}`, { accessToken });
}

export async function updateLiquidationPlan(
  accessToken: string,
  planId: string,
  payload: import("@/lib/api/admin/types").UpdateLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}`, {
    accessToken,
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export async function deleteLiquidationPlan(accessToken: string, planId: string): Promise<void> {
  await apiRequest<void>(`${LIQUIDATION_BASE}/plans/${planId}`, {
    accessToken,
    method: "DELETE",
  });
}

// ── Plan Status Transitions ─────────────────────

export async function submitLiquidationPlan(
  accessToken: string,
  planId: string,
  payload?: import("@/lib/api/admin/types").SubmitLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}/submit`, {
    accessToken,
    method: "POST",
    body: payload ? JSON.stringify(payload) : undefined,
  });
}

export async function approveLiquidationPlan(
  accessToken: string,
  planId: string,
  payload?: import("@/lib/api/admin/types").ApproveLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}/approve`, {
    accessToken,
    method: "POST",
    body: payload ? JSON.stringify(payload) : undefined,
  });
}

export async function rejectLiquidationPlan(
  accessToken: string,
  planId: string,
  payload: import("@/lib/api/admin/types").RejectLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}/reject`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function executeLiquidationPlan(
  accessToken: string,
  planId: string,
  payload?: import("@/lib/api/admin/types").ExecuteLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}/execute`, {
    accessToken,
    method: "POST",
    body: payload ? JSON.stringify(payload) : undefined,
  });
}

export async function cancelLiquidationPlan(
  accessToken: string,
  planId: string,
  payload: import("@/lib/api/admin/types").CancelLiquidationPlanRequest,
): Promise<import("@/lib/api/admin/types").LiquidationPlan> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationPlan>(`${LIQUIDATION_BASE}/plans/${planId}/cancel`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

// ── Tasks ──────────────────────────────────────

export async function getLiquidationPlanTasks(
  accessToken: string,
  planId: string,
): Promise<import("@/lib/api/admin/types").LiquidationTask[]> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationTask[]>(`${LIQUIDATION_BASE}/plans/${planId}/tasks`, { accessToken });
}

export async function getLiquidationTasksByStatus(
  accessToken: string,
  planId: string,
  status: import("@/lib/api/admin/types").LiquidationTaskStatus,
): Promise<import("@/lib/api/admin/types").LiquidationTask[]> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationTask[]>(
    `${LIQUIDATION_BASE}/plans/${planId}/tasks/status/${status}`,
    { accessToken },
  );
}

export async function retryLiquidationTask(
  accessToken: string,
  taskId: string,
  payload?: import("@/lib/api/admin/types").RetryLiquidationTaskRequest,
): Promise<import("@/lib/api/admin/types").LiquidationTask> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationTask>(`${LIQUIDATION_BASE}/tasks/${taskId}/retry`, {
    accessToken,
    method: "POST",
    body: payload ? JSON.stringify(payload) : undefined,
  });
}

export async function cancelLiquidationTask(
  accessToken: string,
  taskId: string,
  payload: import("@/lib/api/admin/types").CancelLiquidationTaskRequest,
): Promise<import("@/lib/api/admin/types").LiquidationTask> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationTask>(`${LIQUIDATION_BASE}/tasks/${taskId}/cancel`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

// ── Tax Lots ────────────────────────────────────

export async function getLiquidationPlanTaxLots(
  accessToken: string,
  planId: string,
): Promise<import("@/lib/api/admin/types").TaxLot[]> {
  return apiRequest<import("@/lib/api/admin/types").TaxLot[]>(`${LIQUIDATION_BASE}/plans/${planId}/tax-lots`, { accessToken });
}

export async function createTaxLot(
  accessToken: string,
  payload: import("@/lib/api/admin/types").CreateTaxLotRequest,
): Promise<import("@/lib/api/admin/types").TaxLot> {
  return apiRequest<import("@/lib/api/admin/types").TaxLot>(`${LIQUIDATION_BASE}/tax-lots`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateTaxLot(
  accessToken: string,
  lotId: string,
  payload: import("@/lib/api/admin/types").UpdateTaxLotRequest,
): Promise<import("@/lib/api/admin/types").TaxLot> {
  return apiRequest<import("@/lib/api/admin/types").TaxLot>(`${LIQUIDATION_BASE}/tax-lots/${lotId}`, {
    accessToken,
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export async function assignTaxLots(
  accessToken: string,
  planId: string,
  payload: import("@/lib/api/admin/types").AssignTaxLotsRequest,
): Promise<import("@/lib/api/admin/types").AssignTaxLotsResponse> {
  return apiRequest<import("@/lib/api/admin/types").AssignTaxLotsResponse>(
    `${LIQUIDATION_BASE}/plans/${planId}/tax-lots/assign`,
    {
      accessToken,
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function getTaskTaxLotAssignments(
  accessToken: string,
  taskId: string,
): Promise<import("@/lib/api/admin/types").TaxLotAssignment[]> {
  return apiRequest<import("@/lib/api/admin/types").TaxLotAssignment[]>(
    `${LIQUIDATION_BASE}/tasks/${taskId}/assignments`,
    { accessToken },
  );
}

export async function releaseTaxLotAssignment(
  accessToken: string,
  assignmentId: string,
): Promise<import("@/lib/api/admin/types").TaxLotAssignment> {
  return apiRequest<import("@/lib/api/admin/types").TaxLotAssignment>(
    `${LIQUIDATION_BASE}/assignments/${assignmentId}/release`,
    {
      accessToken,
      method: "POST",
    },
  );
}

// ── Bulk Orders ─────────────────────────────────

export async function createBulkOrders(
  accessToken: string,
  planId: string,
  payload: import("@/lib/api/admin/types").CreateBulkOrdersRequest,
): Promise<import("@/lib/api/admin/types").BulkOrderBatch> {
  return apiRequest<import("@/lib/api/admin/types").BulkOrderBatch>(
    `${LIQUIDATION_BASE}/plans/${planId}/bulk-orders`,
    {
      accessToken,
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function getBulkOrderBatch(
  accessToken: string,
  batchId: string,
): Promise<import("@/lib/api/admin/types").BulkOrderBatch> {
  return apiRequest<import("@/lib/api/admin/types").BulkOrderBatch>(`${LIQUIDATION_BASE}/bulk-orders/${batchId}`, { accessToken });
}

// ── Progress & Strategies ───────────────────────

export async function getLiquidationProgress(
  accessToken: string,
  planId: string,
): Promise<import("@/lib/api/admin/types").LiquidationProgress> {
  return apiRequest<import("@/lib/api/admin/types").LiquidationProgress>(
    `${LIQUIDATION_BASE}/plans/${planId}/progress`,
    { accessToken },
  );
}

export async function getTaxLotStrategies(
  accessToken: string,
): Promise<import("@/lib/api/admin/types").TaxLotStrategyInfo[]> {
  return apiRequest<import("@/lib/api/admin/types").TaxLotStrategyInfo[]>(`${LIQUIDATION_BASE}/tax-lot-strategies`, { accessToken });
}

