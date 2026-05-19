"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { listMarketSymbols } from "@/lib/api/market-data";

export function useMarketSymbols() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["market-data", "symbols", "inventory"],
    queryFn: () => listMarketSymbols(accessToken ?? ""),
    enabled: Boolean(accessToken),
    staleTime: 5 * 60 * 1000,
    select: (data) =>
      data
        .map((item) => item.symbol.trim().toUpperCase())
        .filter(Boolean)
        .sort((a, b) => a.localeCompare(b)),
  });
}
