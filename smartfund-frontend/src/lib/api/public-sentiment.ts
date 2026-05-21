import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { getClientEnv } from "@/lib/env/client";
import { getServerEnv } from "@/lib/env/server";
import type { SentimentNewsItem, TickerSentimentResult } from "@/lib/api/sentiment";

type PublicSentimentParams = {
  lookbackHours?: number;
  limit?: number;
};

async function publicGet<T>(path: string): Promise<T> {
  const env = getServerEnv();
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`Public sentiment request failed: ${response.status}`);
  }

  return response.json() as Promise<T>;
}

function buildQuery(params: PublicSentimentParams = {}): string {
  const search = new URLSearchParams();
  if (params.lookbackHours !== undefined) {
    search.set("lookback_hours", String(params.lookbackHours));
  }
  if (params.limit !== undefined) {
    search.set("limit", String(params.limit));
  }
  const query = search.toString();
  return query ? `?${query}` : "";
}

export async function getPublicTickerSentiment(
  ticker: string,
  params: PublicSentimentParams = {},
): Promise<TickerSentimentResult | null> {
  try {
    const path = `/api/sentiment/v1/public/ticker/${encodeURIComponent(ticker)}${buildQuery(params)}`;
    return await publicGet<TickerSentimentResult>(path);
  } catch {
    return null;
  }
}

/** Client-side fetch for guest sentiment tiles (browser). */
export async function fetchPublicTickerSentimentClient(
  ticker: string,
  params: PublicSentimentParams = {},
): Promise<TickerSentimentResult> {
  const env = getClientEnv();
  const path = `/api/sentiment/v1/public/ticker/${encodeURIComponent(ticker)}${buildQuery(params)}`;
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });
  if (!response.ok) {
    let detail = `HTTP ${response.status}`;
    try {
      const body = (await response.json()) as { detail?: string };
      if (body.detail) detail = body.detail;
    } catch {
      // ignore parse errors
    }
    throw new Error(detail);
  }
  return response.json() as Promise<TickerSentimentResult>;
}

export async function getPublicTickerNews(
  ticker: string,
  limit = 12,
): Promise<SentimentNewsItem[]> {
  try {
    const path = `/api/sentiment/v1/public/news/${encodeURIComponent(ticker)}?limit=${limit}`;
    return (await publicGet<SentimentNewsItem[]>(path)) ?? [];
  } catch {
    return [];
  }
}

export async function fetchPublicTickerNewsClient(
  ticker: string,
  limit = 12,
): Promise<SentimentNewsItem[]> {
  const env = getClientEnv();
  const path = `/api/sentiment/v1/public/news/${encodeURIComponent(ticker)}?limit=${limit}`;
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });
  if (!response.ok) {
    throw new Error(`Public news failed: ${response.status}`);
  }
  return response.json() as Promise<SentimentNewsItem[]>;
}

export async function getPublicLandingSentiment(
  tickers: string[],
  params: PublicSentimentParams = {},
): Promise<Record<string, TickerSentimentResult>> {
  const entries = await Promise.all(
    tickers.map(async (ticker) => {
      const data = await getPublicTickerSentiment(ticker, params);
      return [ticker, data] as const;
    }),
  );
  const result: Record<string, TickerSentimentResult> = {};
  for (const [ticker, data] of entries) {
    if (data) result[ticker] = data;
  }
  return result;
}
