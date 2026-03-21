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

