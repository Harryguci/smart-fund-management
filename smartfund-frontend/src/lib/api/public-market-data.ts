import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { getClientEnv } from "@/lib/env/client";
import { getServerEnv } from "@/lib/env/server";
import type {
  BenchmarkConfig,
  MarketQuote,
  QuoteHistoryResponse,
} from "@/lib/api/market-data";

async function publicGet<T>(path: string): Promise<T | null> {
  try {
    const env = getServerEnv();
    const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
      headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
      cache: "no-store",
    });
    if (!response.ok) return null;
    return response.json() as Promise<T>;
  } catch {
    return null;
  }
}

async function publicFetchClient<T>(path: string): Promise<T> {
  const env = getClientEnv();
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });
  if (!response.ok) {
    throw new Error(`Public market data failed: ${response.status}`);
  }
  return response.json() as Promise<T>;
}

export async function getPublicBenchmarks(): Promise<BenchmarkConfig[]> {
  return (await publicGet<BenchmarkConfig[]>("/api/market-data/v1/public/benchmarks")) ?? [];
}

export async function getPublicLatestQuotes(symbols: string[]): Promise<MarketQuote[]> {
  if (symbols.length === 0) return [];
  const search = new URLSearchParams({ symbols: symbols.join(",") });
  return (
    (await publicGet<MarketQuote[]>(
      `/api/market-data/v1/public/quotes?${search.toString()}`,
    )) ?? []
  );
}

export async function getPublicQuoteHistory(
  symbol: string,
  limit = 32,
): Promise<QuoteHistoryResponse | null> {
  const search = new URLSearchParams({ limit: String(limit) });
  return publicGet<QuoteHistoryResponse>(
    `/api/market-data/v1/public/history/${encodeURIComponent(symbol)}?${search.toString()}`,
  );
}

export async function fetchPublicBenchmarksClient(): Promise<BenchmarkConfig[]> {
  return publicFetchClient<BenchmarkConfig[]>("/api/market-data/v1/public/benchmarks");
}

export async function fetchPublicLatestQuotesClient(
  symbols: string[],
): Promise<MarketQuote[]> {
  if (symbols.length === 0) return [];
  const search = new URLSearchParams({ symbols: symbols.join(",") });
  return publicFetchClient<MarketQuote[]>(
    `/api/market-data/v1/public/quotes?${search.toString()}`,
  );
}

export async function fetchPublicQuoteHistoryClient(
  symbol: string,
  limit = 32,
): Promise<QuoteHistoryResponse> {
  const search = new URLSearchParams({ limit: String(limit) });
  return publicFetchClient<QuoteHistoryResponse>(
    `/api/market-data/v1/public/history/${encodeURIComponent(symbol)}?${search.toString()}`,
  );
}
