import { apiRequest } from "@/lib/api/http";
import type { PortfolioValuationPreview, TradingExecution, TradingOrder, TradingOrderHistoryEntry, TradingPortfolio, TradingPosition } from "@/lib/api/admin/types";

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
  orderType: "Market" | "Limit";
  quantity: number;
  limitPrice?: number | null;
  notes?: string | null;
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

export async function previewTradingPortfolioValuation(accessToken: string, portfolioId: string): Promise<PortfolioValuationPreview> {
  return apiRequest<PortfolioValuationPreview>(`/api/admin/trading/portfolios/${portfolioId}/valuation/preview`, {
    accessToken,
    method: "POST",
  });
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

