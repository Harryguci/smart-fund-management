"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getLatestQuote, MarketQuote } from "@/lib/api/market-data";

type UseMarketQuoteOptions = {
  symbol: string;
  refetchIntervalMs?: number;
};

export function useMarketQuote({ symbol, refetchIntervalMs }: UseMarketQuoteOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const enabled = Boolean(accessToken && symbol);

  return useQuery<MarketQuote>({
    queryKey: ["market-data", "quote", symbol.toUpperCase()],
    enabled,
    refetchInterval: refetchIntervalMs,
    queryFn: () => getLatestQuote(symbol, accessToken ?? ""),
  });
}

