"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getTradingPortfolios } from "@/lib/api/admin/trading";
import type { TradingPortfolio } from "@/lib/api/admin/types";

export function useTradingPortfolios(fundId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingPortfolio[]>({
    queryKey: ["admin", "trading", "portfolios", fundId],
    enabled: Boolean(accessToken) && Boolean(fundId),
    queryFn: () => getTradingPortfolios(accessToken ?? "", { fundId: fundId ?? undefined }),
  });
}

