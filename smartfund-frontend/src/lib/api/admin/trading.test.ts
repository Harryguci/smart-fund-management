import { describe, it, expect, vi, beforeEach } from "vitest";
import {
  approveTradingOrder,
  cancelTradingOrder,
  createTradingOrder,
  getTradingPortfolios,
  getTradingExecutions,
  getTradingOrderHistory,
  getTradingOrders,
  getTradingPositions,
  previewTradingPortfolioValuation,
  recordTradingExecution,
  rejectTradingOrder,
  submitTradingOrder,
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

