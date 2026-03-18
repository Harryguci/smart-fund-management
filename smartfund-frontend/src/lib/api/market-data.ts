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
};

export type QuoteHistoryPoint = {
  symbol: string;
  tsUtc: string;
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

