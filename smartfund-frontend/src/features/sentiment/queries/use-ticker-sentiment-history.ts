"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import {
  getTickerSentimentHistory,
  TickerAggregateHistoryResponse,
} from "@/lib/api/sentiment";

type UseTickerSentimentHistoryOptions = {
  ticker: string;
  periodType?: "hourly" | "daily";
  days?: number;
};

export function useTickerSentimentHistory({
  ticker,
  periodType = "daily",
  days = 30,
}: UseTickerSentimentHistoryOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const enabled = Boolean(accessToken && ticker);

  return useQuery<TickerAggregateHistoryResponse>({
    queryKey: ["sentiment", "history", ticker.toUpperCase(), periodType, days],
    enabled,
    queryFn: () =>
      getTickerSentimentHistory(ticker, accessToken ?? "", {
        periodType,
        days,
      }),
  });
}

