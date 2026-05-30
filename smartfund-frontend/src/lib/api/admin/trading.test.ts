import { describe, it, expect, vi, beforeEach } from "vitest";
import {
  approveTradingOrder,
  approveLiquidationPlan,
  cancelTradingOrder,
  cancelLiquidationPlan,
  cancelLiquidationTask,
  createTradingOrder,
  createBulkOrders,
  createLiquidationPlan,
  createTaxLot,
  deleteLiquidationPlan,
  executeLiquidationPlan,
  getBulkOrderBatch,
  getLiquidationPlan,
  getLiquidationPlans,
  getLiquidationPlanTasks,
  getLiquidationPlanTaxLots,
  getLiquidationProgress,
  getLiquidationTasksByStatus,
  getTaskTaxLotAssignments,
  getTaxLotStrategies,
  getTradingPortfolios,
  getTradingExecutions,
  getTradingOrderHistory,
  getTradingOrders,
  getTradingPositions,
  previewTradingPortfolioValuation,
  recordTradingExecution,
  rejectTradingOrder,
  rejectLiquidationPlan,
  releaseTaxLotAssignment,
  retryLiquidationTask,
  submitTradingOrder,
  submitLiquidationPlan,
  updateLiquidationPlan,
  updateTaxLot,
  assignTaxLots,
} from "@/lib/api/admin/trading";

vi.mock("@/lib/api/http", () => ({
  apiRequest: vi.fn(),
}));

import * as HttpModule from "@/lib/api/http";

const apiRequest = HttpModule.apiRequest as ReturnType<typeof vi.fn>;
const ACCESS_TOKEN = "test-access-token";

beforeEach(() => {
  apiRequest.mockReset();
});

describe("admin trading APIs", () => {
  it("calls /api/admin/trading/portfolios with fundId", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getTradingPortfolios(ACCESS_TOKEN, { fundId: "FUND-1" });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/portfolios?fundId=FUND-1", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("builds orders query string from filters", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getTradingOrders(ACCESS_TOKEN, {
      portfolioId: "p-1",
      status: "Draft",
      symbol: "AAPL",
      page: 1,
      pageSize: 100,
    });

    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/orders?portfolioId=p-1&status=Draft&symbol=AAPL&page=1&pageSize=100",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("posts create order payload", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = {
      portfolioId: "portfolio-uuid",
      side: "Buy" as const,
      symbol: "AAPL",
      assetClass: "Stock" as const,
      orderType: "Limit" as const,
      quantity: 10,
      limitPrice: 190,
      notes: "test",
    };

    await createTradingOrder(ACCESS_TOKEN, payload);

    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify(payload),
    });
  });

  it("calls order transitions", async () => {
    apiRequest.mockResolvedValueOnce({});
    await submitTradingOrder(ACCESS_TOKEN, "o-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/submit", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });

    apiRequest.mockResolvedValueOnce({});
    await approveTradingOrder(ACCESS_TOKEN, "o-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/approve", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });

    apiRequest.mockResolvedValueOnce({});
    await rejectTradingOrder(ACCESS_TOKEN, "o-1", "no");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/reject", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ reason: "no" }),
    });

    apiRequest.mockResolvedValueOnce({});
    await cancelTradingOrder(ACCESS_TOKEN, "o-1", "cancel");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/cancel", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ reason: "cancel" }),
    });
  });

  it("calls history/executions/positions and valuation", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getTradingOrderHistory(ACCESS_TOKEN, "o-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/history", {
      accessToken: ACCESS_TOKEN,
    });

    apiRequest.mockResolvedValueOnce([]);
    await getTradingExecutions(ACCESS_TOKEN, "o-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/executions", {
      accessToken: ACCESS_TOKEN,
    });

    apiRequest.mockResolvedValueOnce({});
    await recordTradingExecution(ACCESS_TOKEN, "o-1", {
      executedQty: 1,
      executedPrice: 100,
      executedAt: "2026-03-19T00:00:00.000Z",
      venue: null,
    });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/orders/o-1/executions", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({
        executedQty: 1,
        executedPrice: 100,
        executedAt: "2026-03-19T00:00:00.000Z",
        venue: null,
      }),
    });

    apiRequest.mockResolvedValueOnce([]);
    await getTradingPositions(ACCESS_TOKEN, "p-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/portfolios/p-1/positions", {
      accessToken: ACCESS_TOKEN,
    });

    apiRequest.mockResolvedValueOnce({});
    await previewTradingPortfolioValuation(ACCESS_TOKEN, "p-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/portfolios/p-1/valuation/preview", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });
  });
});

describe("liquidation APIs", () => {
  it("creates a liquidation plan", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = {
      portfolioId: "p-1",
      name: "Sell AAPL",
      liquidationType: "PartialDivestment" as const,
      taxLotStrategy: "FIFO" as const,
      currency: "USD",
      allowPartialExecution: true,
    };
    await createLiquidationPlan(ACCESS_TOKEN, payload);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify(payload),
    });
  });

  it("gets liquidation plans with filters", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getLiquidationPlans(ACCESS_TOKEN, {
      portfolioId: "p-1",
      status: "Draft",
      page: 1,
      pageSize: 20,
    });
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/plans?portfolioId=p-1&status=Draft&page=1&pageSize=20",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("gets a single liquidation plan", async () => {
    apiRequest.mockResolvedValueOnce({});
    await getLiquidationPlan(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("updates a liquidation plan", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = { name: "Updated plan", notes: "revised" };
    await updateLiquidationPlan(ACCESS_TOKEN, "plan-1", payload);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1", {
      accessToken: ACCESS_TOKEN,
      method: "PUT",
      body: JSON.stringify(payload),
    });
  });

  it("deletes a liquidation plan", async () => {
    apiRequest.mockResolvedValueOnce(undefined);
    await deleteLiquidationPlan(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1", {
      accessToken: ACCESS_TOKEN,
      method: "DELETE",
    });
  });

  it("calls liquidation plan transitions", async () => {
    apiRequest.mockResolvedValueOnce({});
    await submitLiquidationPlan(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/submit", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });

    apiRequest.mockResolvedValueOnce({});
    await approveLiquidationPlan(ACCESS_TOKEN, "plan-1", { notes: "ok" });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/approve", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ notes: "ok" }),
    });

    apiRequest.mockResolvedValueOnce({});
    await rejectLiquidationPlan(ACCESS_TOKEN, "plan-1", { reason: "not now" });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/reject", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ reason: "not now" }),
    });

    apiRequest.mockResolvedValueOnce({});
    await executeLiquidationPlan(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/execute", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });

    apiRequest.mockResolvedValueOnce({});
    await cancelLiquidationPlan(ACCESS_TOKEN, "plan-1", { reason: "changed mind" });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/cancel", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ reason: "changed mind" }),
    });
  });

  it("gets liquidation plan tasks", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getLiquidationPlanTasks(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/tasks", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("gets tasks by status", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getLiquidationTasksByStatus(ACCESS_TOKEN, "plan-1", "Pending");
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/plans/plan-1/tasks/status/Pending",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("retries a liquidation task", async () => {
    apiRequest.mockResolvedValueOnce({});
    await retryLiquidationTask(ACCESS_TOKEN, "task-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/tasks/task-1/retry", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });
  });

  it("cancels a liquidation task with reason", async () => {
    apiRequest.mockResolvedValueOnce({});
    await cancelLiquidationTask(ACCESS_TOKEN, "task-1", { reason: "no longer needed" });
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/tasks/task-1/cancel", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify({ reason: "no longer needed" }),
    });
  });

  it("gets tax lots for a plan", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getLiquidationPlanTaxLots(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/plans/plan-1/tax-lots", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("creates a tax lot", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = {
      symbol: "AAPL",
      quantity: 100,
      costBasis: 15000,
      costPerUnit: 150,
      purchaseDate: "2026-01-15T00:00:00Z",
    };
    await createTaxLot(ACCESS_TOKEN, payload);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/tax-lots", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
      body: JSON.stringify(payload),
    });
  });

  it("updates a tax lot", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = { isActive: false, notes: "archived" };
    await updateTaxLot(ACCESS_TOKEN, "lot-1", payload);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/trading/liquidation/tax-lots/lot-1", {
      accessToken: ACCESS_TOKEN,
      method: "PUT",
      body: JSON.stringify(payload),
    });
  });

  it("assigns tax lots", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = { planId: "plan-1", symbol: "AAPL", quantity: 50, strategy: "FIFO" as const };
    await assignTaxLots(ACCESS_TOKEN, "plan-1", payload);
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/plans/plan-1/tax-lots/assign",
      { accessToken: ACCESS_TOKEN, method: "POST", body: JSON.stringify(payload) },
    );
  });

  it("gets task tax lot assignments", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getTaskTaxLotAssignments(ACCESS_TOKEN, "task-1");
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/tasks/task-1/assignments",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("releases a tax lot assignment", async () => {
    apiRequest.mockResolvedValueOnce({});
    await releaseTaxLotAssignment(ACCESS_TOKEN, "assign-1");
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/assignments/assign-1/release",
      { accessToken: ACCESS_TOKEN, method: "POST" },
    );
  });

  it("creates bulk orders", async () => {
    apiRequest.mockResolvedValueOnce({});
    const payload = { planId: "plan-1", taskIds: ["task-1", "task-2"], dryRun: true };
    await createBulkOrders(ACCESS_TOKEN, "plan-1", payload);
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/plans/plan-1/bulk-orders",
      { accessToken: ACCESS_TOKEN, method: "POST", body: JSON.stringify(payload) },
    );
  });

  it("gets a bulk order batch", async () => {
    apiRequest.mockResolvedValueOnce({});
    await getBulkOrderBatch(ACCESS_TOKEN, "batch-1");
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/bulk-orders/batch-1",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("gets liquidation progress", async () => {
    apiRequest.mockResolvedValueOnce({});
    await getLiquidationProgress(ACCESS_TOKEN, "plan-1");
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/plans/plan-1/progress",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("gets available tax lot strategies", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getTaxLotStrategies(ACCESS_TOKEN);
    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/trading/liquidation/tax-lot-strategies",
      { accessToken: ACCESS_TOKEN },
    );
  });
});

