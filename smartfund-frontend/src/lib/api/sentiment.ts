import { apiRequest } from "@/lib/api/http";

export type SentimentScore = {
  sentiment: "bullish" | "bearish" | "neutral";
  confidence: number;
  bullish_score: number;
  bearish_score: number;
  neutral_score: number;
};

export type TickerSentimentResult = SentimentScore & {
  ticker: string;
  article_count: number;
  from_timestamp: string;
  to_timestamp: string;
  provider_used: string;
  cache_hit: boolean;
};

export type TickerAggregatePoint = {
  timestamp: string;
  period_type: "hourly" | "daily" | "weekly";
  sentiment: "bullish" | "bearish" | "neutral";
  confidence: number;
  bullish_score: number;
  bearish_score: number;
  neutral_score: number;
  article_count: number;
};

export type TickerAggregateHistoryResponse = {
  ticker: string;
  period_type: "hourly" | "daily" | "weekly";
  points: TickerAggregatePoint[];
};

export type TickerHistoryPoint = {
  timestamp: string;
  sentiment: "bullish" | "bearish" | "neutral";
  bullish_score: number;
  bearish_score: number;
  neutral_score: number;
  article_count: number;
};

export type TickerSentimentHistoryResponse = {
  ticker: string;
  points: TickerHistoryPoint[];
};

type TickerSentimentParams = {
  lookbackHours?: number;
  limit?: number;
};

type TickerHistoryParams = {
  periodType?: "hourly" | "daily";
  days?: number;
};

type RawHistoryParams = {
  days?: number;
};

export async function getTickerSentiment(
  ticker: string,
  accessToken: string,
  params: TickerSentimentParams = {},
): Promise<TickerSentimentResult> {
  const search = new URLSearchParams();
  if (params.lookbackHours !== undefined) {
    search.set("lookback_hours", String(params.lookbackHours));
  }
  if (params.limit !== undefined) {
    search.set("limit", String(params.limit));
  }
  const query = search.toString();
  const path = `/api/sentiment/v1/sentiment/ticker/${encodeURIComponent(ticker)}${
    query ? `?${query}` : ""
  }`;
  return apiRequest<TickerSentimentResult>(path, { accessToken });
}

export async function getTickerSentimentHistory(
  ticker: string,
  accessToken: string,
  params: TickerHistoryParams = {},
): Promise<TickerAggregateHistoryResponse> {
  const search = new URLSearchParams();
  search.set("period_type", params.periodType ?? "daily");
  if (params.days !== undefined) {
    search.set("days", String(params.days));
  }
  const query = search.toString();
  const path = `/api/sentiment/v1/sentiment/history/${encodeURIComponent(ticker)}${
    query ? `?${query}` : ""
  }`;
  return apiRequest<TickerAggregateHistoryResponse>(path, { accessToken });
}

export async function getTickerSentimentHistoryRaw(
  ticker: string,
  accessToken: string,
  params: RawHistoryParams = {},
): Promise<TickerSentimentHistoryResponse> {
  const search = new URLSearchParams();
  if (params.days !== undefined) {
    search.set("days", String(params.days));
  }
  const query = search.toString();
  const path = `/api/sentiment/v1/sentiment/history/raw/${encodeURIComponent(ticker)}${
    query ? `?${query}` : ""
  }`;
  return apiRequest<TickerSentimentHistoryResponse>(path, { accessToken });
}

