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
}

export interface EodBarsResponse {
  symbol: string;
  exchange: string | null;
  bars: EodBar[];
}

export function useStockHistory(symbol: string) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["stock-history", symbol],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return apiRequest<EodBarsResponse>(`/api/market-data/v1/eod/bars/${symbol}?limit=100`, {
        accessToken,
      });
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 5 * 60 * 1000,
  });
}
