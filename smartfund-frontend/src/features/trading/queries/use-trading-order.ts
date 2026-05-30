"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getTradingOrder } from "@/lib/api/admin/trading";
import type { TradingOrder } from "@/lib/api/admin/types";

export function useTradingOrder(orderId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<TradingOrder>({
    queryKey: ["admin", "trading", "orders", orderId],
    enabled: Boolean(accessToken) && Boolean(orderId),
    queryFn: () => getTradingOrder(accessToken ?? "", orderId ?? ""),
  });
}
