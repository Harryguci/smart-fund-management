import { apiRequest } from "@/lib/api/http";

export type MarketQuote = {
  symbol: string;
  currency: string;
  lastPrice: number;
  bid?: number | null;
  ask?: number | null;
  volume?: number | null;
  tsUtc: string;
  providerTsUtc?: string | null;
  provider: string;
  sequence?: number | null;
  previousLastPrice?: number | null;
  change?: number | null;
  changePercent?: number | null;
  isPriceOverridden?: boolean;
};

export type BenchmarkConfig = {
  key: string;
  symbol: string;
  displayName: string;
};

export type MarketSymbolConfig = {
  symbol: string;
  isActive: boolean;
  pollingTier: string;
  providerName?: string;
  createdAt: string;
};

export type QuoteHistoryPoint = {
  symbol: string;
  tsUtc: string;
  providerTsUtc?: string | null;
  sequence?: number | null;
  lastPrice: number;
  bid?: number | null;
  ask?: number | null;
  volume?: number | null;
  currency: string;
  provider: string;
};

export type QuoteHistoryResponse = {
  symbol: string;
  points: QuoteHistoryPoint[];
};

export type SchedulerSettings = {
  pollingIntervalSeconds: number;
  startTimeUtc: string;
  endTimeUtc: string;
  ignoredDates: string[];
  ignoredDaysOfWeek: number[];
  updatedAt: string;
};

export type UpdateSchedulerRequest = {
  pollingIntervalSeconds?: number;
  startTimeUtc?: string;
  endTimeUtc?: string;
  ignoredDates?: string[];
  ignoredDaysOfWeek?: number[];
};


export async function getLatestQuote(
  symbol: string,
  accessToken: string,
): Promise<MarketQuote> {
  const path = `/api/market-data/v1/quotes/${encodeURIComponent(symbol)}`;
  return apiRequest<MarketQuote>(path, { accessToken });
}

export async function getLatestQuotes(
  symbols: string[],
  accessToken: string,
): Promise<MarketQuote[]> {
  const search = new URLSearchParams();
  search.set("symbols", symbols.join(","));
  const path = `/api/market-data/v1/quotes?${search.toString()}`;
  return apiRequest<MarketQuote[]>(path, { accessToken });
}

export async function getQuoteHistory(
  symbol: string,
  accessToken: string,
  params: { from?: string; to?: string; limit?: number } = {},
): Promise<QuoteHistoryResponse> {
  const search = new URLSearchParams();
  if (params.from) search.set("from", params.from);
  if (params.to) search.set("to", params.to);
  if (params.limit !== undefined) search.set("limit", String(params.limit));
  const path = `/api/market-data/v1/history/${encodeURIComponent(symbol)}?${search.toString()}`;
  return apiRequest<QuoteHistoryResponse>(path, { accessToken });
}

export async function getBenchmarkConfig(accessToken: string): Promise<BenchmarkConfig[]> {
  return apiRequest<BenchmarkConfig[]>("/api/market-data/v1/benchmarks", { accessToken });
}

export async function listMarketSymbols(accessToken: string): Promise<MarketSymbolConfig[]> {
  return apiRequest<MarketSymbolConfig[]>("/api/market-data/v1/symbols", { accessToken });
}

export type UpsertMarketSymbolRequest = {
  symbol: string;
  isActive?: boolean;
  pollingTier?: string;
};

export async function upsertMarketSymbol(
  request: UpsertMarketSymbolRequest,
  accessToken: string,
): Promise<{ symbol: string; isActive: boolean; pollingTier: string }> {
  const path = `/api/market-data/v1/symbols`;
  return apiRequest<{ symbol: string; isActive: boolean; pollingTier: string }>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify({
      symbol: request.symbol,
      isActive: request.isActive ?? true,
      pollingTier: request.pollingTier ?? "default",
    }),
  });
}

export type UpsertPriceOverrideRequest = {
  symbol: string;
  overridePrice: number;
  reason?: string;
};

export async function upsertPriceOverride(
  request: UpsertPriceOverrideRequest,
  accessToken: string,
): Promise<{ symbol: string; overridePrice: number; reason?: string | null; updatedAtUtc: string }> {
  return apiRequest(`/api/market-data/v1/overrides`, {
    accessToken,
    method: "POST",
    body: JSON.stringify({
      symbol: request.symbol,
      overridePrice: request.overridePrice,
      reason: request.reason ?? null,
    }),
  });
}

export async function deletePriceOverride(symbol: string, accessToken: string): Promise<void> {
  await apiRequest<void>(`/api/market-data/v1/overrides/${encodeURIComponent(symbol)}`, {
    accessToken,
    method: "DELETE",
  });
}

export type AlertEvent = {
  id: string;
  ruleId: string;
  symbol: string;
  condition: string;
  threshold: number;
  triggerPrice: number;
  severity: string;
  triggeredAt: string;
};

export async function getAlertEvents(
  accessToken: string,
  params: { symbol?: string; limit?: number } = {},
): Promise<AlertEvent[]> {
  const search = new URLSearchParams();
  if (params.symbol) search.set("symbol", params.symbol);
  if (params.limit !== undefined) search.set("limit", String(params.limit));
  const path = `/api/market-data/v1/alerts/events?${search.toString()}`;
  return apiRequest<AlertEvent[]>(path, { accessToken });
}

export async function getSchedulerSettings(accessToken: string): Promise<SchedulerSettings> {
  return apiRequest<SchedulerSettings>("/api/market-data/v1/scheduler/settings", { accessToken });
}

export async function updateSchedulerSettings(
  request: UpdateSchedulerRequest,
  accessToken: string,
): Promise<SchedulerSettings> {
  return apiRequest<SchedulerSettings>("/api/market-data/v1/scheduler/settings", {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
  });
}

export async function deleteMarketSymbol(symbol: string, accessToken: string): Promise<void> {
  await apiRequest<void>(`/api/market-data/v1/symbols/${encodeURIComponent(symbol)}`, {
    accessToken,
    method: "DELETE",
  });
}

export async function triggerSync(accessToken: string): Promise<void> {
  await apiRequest<void>("/api/market-data/v1/scheduler/trigger", {
    accessToken,
    method: "POST",
  });
}


