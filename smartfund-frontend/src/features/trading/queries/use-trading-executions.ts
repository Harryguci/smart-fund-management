"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  getTradingExecutions,
  recordTradingExecution,
} from "@/lib/api/admin/trading";
import type { TradingExecution } from "@/lib/api/admin/types";

export function useTradingExecutions(orderId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingExecution[]>({
    queryKey: ["admin", "trading", "orders", orderId, "executions"],
    enabled: Boolean(accessToken) && Boolean(orderId),
    queryFn: () => getTradingExecutions(accessToken ?? "", orderId ?? ""),
  });
}

export function useRecordTradingExecutionMutation(orderId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: {
      executedQty: number;
      executedPrice: number;
      executedAt: string;
      venue?: string | null;
    }) => recordTradingExecution(accessToken ?? "", orderId ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId, "executions"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId, "history"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "portfolios"],
      });
    },
    onError: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId],
      });
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders", orderId, "executions"],
      });
    },
  });
}
