"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getLatestQuotes, MarketQuote } from "@/lib/api/market-data";

type UseMarketQuotesBatchOptions = {
  symbols: string[];
  refetchIntervalMs?: number;
};

export function useMarketQuotesBatch({
  symbols,
  refetchIntervalMs,
}: UseMarketQuotesBatchOptions) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const normalizedSymbols = (symbols ?? [])
    .map((s) => s.trim().toUpperCase())
    .filter((s) => s.length > 0);

  const enabled = Boolean(accessToken && normalizedSymbols.length > 0);

  return useQuery<MarketQuote[]>({
    queryKey: ["market-data", "quotes-batch", normalizedSymbols],
    enabled,
    refetchInterval: refetchIntervalMs,
    queryFn: () => getLatestQuotes(normalizedSymbols, accessToken ?? ""),
  });
}

