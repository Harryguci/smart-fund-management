"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getTradingPositions } from "@/lib/api/admin/trading";
import type { TradingPosition } from "@/lib/api/admin/types";

export function useTradingPositions(portfolioId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingPosition[]>({
    queryKey: ["admin", "trading", "portfolios", portfolioId, "positions"],
    enabled: Boolean(accessToken) && Boolean(portfolioId),
    queryFn: () => getTradingPositions(accessToken ?? "", portfolioId ?? ""),
  });
}

