"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getTickerSentiment, TickerSentimentResult } from "@/lib/api/sentiment";

type UseTickerSentimentOptions = {
  ticker: string;
  lookbackHours?: number;
  limit?: number;
};

export function useTickerSentiment({
  ticker,
  lookbackHours = 24,
  limit = 50,
}: UseTickerSentimentOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const enabled = Boolean(accessToken && ticker);

  return useQuery<TickerSentimentResult>({
    queryKey: ["sentiment", "ticker", ticker.toUpperCase(), lookbackHours, limit],
    enabled,
    queryFn: () =>
      getTickerSentiment(ticker, accessToken ?? "", {
        lookbackHours,
        limit,
      }),
  });
}

