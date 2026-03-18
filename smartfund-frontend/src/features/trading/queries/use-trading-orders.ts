"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getTradingOrderHistory, getTradingOrders } from "@/lib/api/admin/trading";
import type { TradingOrder, TradingOrderHistoryEntry } from "@/lib/api/admin/types";
import type { TradingOrdersFilters } from "@/lib/api/admin/trading";

export function useTradingOrders(filters: TradingOrdersFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingOrder[]>({
    queryKey: ["admin", "trading", "orders", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getTradingOrders(accessToken ?? "", filters),
  });
}

export function useTradingOrderHistory(orderId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingOrderHistoryEntry[]>({
    queryKey: ["admin", "trading", "orders", orderId, "history"],
    enabled: Boolean(accessToken) && Boolean(orderId),
    queryFn: () => getTradingOrderHistory(accessToken ?? "", orderId ?? ""),
  });
}

