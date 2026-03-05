"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getQuoteHistory, QuoteHistoryResponse } from "@/lib/api/market-data";

type UseMarketHistoryOptions = {
  symbol: string;
  limit?: number;
};

export function useMarketHistory({ symbol, limit = 120 }: UseMarketHistoryOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const enabled = Boolean(accessToken && symbol);

  return useQuery<QuoteHistoryResponse>({
    queryKey: ["market-data", "history", symbol.toUpperCase(), limit],
    enabled,
    queryFn: () => getQuoteHistory(symbol, accessToken ?? "", { limit }),
  });
}

