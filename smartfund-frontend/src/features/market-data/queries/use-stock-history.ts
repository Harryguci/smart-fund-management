import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { apiRequest } from "@/lib/api/http";

export interface EodBar {
  barDate: string;
  open: number;
  high: number;
  low: number;
  close: number;
  volume: number;
  currency: string;
  provider?: string;
  sourceTsUtc?: string | null;
}

export interface IntradayPoint {
  symbol: string;
  tsUtc: string;
  providerTsUtc?: string | null;
  sequence?: number | null;
  lastPrice: number;
  bid?: number;
  ask?: number;
  volume?: number;
  currency?: string;
  provider?: string;
}

export interface IntradayResponse {
  symbol: string;
  points: IntradayPoint[];
}

export interface EodBarsResponse {
  symbol: string;
  exchange: string | null;
  bars: EodBar[];
}

export function useStockHistory(symbol: string, limit: number = 1000) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["stock-history", symbol, limit],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return apiRequest<EodBarsResponse>(
        `/api/market-data/v1/eod/bars/${symbol}?limit=${limit}`,
        {
          accessToken,
        },
      );
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 5 * 60 * 1000,
  });
}
export function useStockIntraday(symbol: string, limit: number = 500) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["stock-intraday", symbol, limit],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return apiRequest<IntradayResponse>(
        `/api/market-data/v1/history/${symbol}?limit=${limit}`,
        {
          accessToken,
        },
      );
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 30 * 1000, // Shorter stale time for intraday
  });
}
