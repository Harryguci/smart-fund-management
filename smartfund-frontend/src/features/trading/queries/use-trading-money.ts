"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  createTradingMoneyFlow,
  getTradingCashBalance,
  getTradingMoneyFlows,
  type CreateTradingMoneyFlowRequest,
  type TradingMoneyFlowFilters,
} from "@/lib/api/admin/trading";
import type { TradingCashBalance, TradingMoneyFlow } from "@/lib/api/admin/types";

export function useTradingCashBalance(
  portfolioId: string | null,
  options: { currency?: string } = {},
) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingCashBalance>({
    queryKey: ["admin", "trading", "portfolios", portfolioId, "cash-balance", options.currency],
    enabled: Boolean(accessToken) && Boolean(portfolioId),
    queryFn: () =>
      getTradingCashBalance(accessToken ?? "", portfolioId ?? "", {
        currency: options.currency,
      }),
  });
}

export function useTradingMoneyFlows(
  portfolioId: string | null,
  filters: TradingMoneyFlowFilters = {},
) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingMoneyFlow[]>({
    queryKey: ["admin", "trading", "portfolios", portfolioId, "money-flows", filters],
    enabled: Boolean(accessToken) && Boolean(portfolioId),
    queryFn: () => getTradingMoneyFlows(accessToken ?? "", portfolioId ?? "", filters),
  });
}

export function useCreateTradingMoneyFlowMutation(portfolioId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateTradingMoneyFlowRequest) =>
      createTradingMoneyFlow(accessToken ?? "", portfolioId ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "portfolios", portfolioId, "cash-balance"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "portfolios", portfolioId, "money-flows"],
      });
    },
  });
}
