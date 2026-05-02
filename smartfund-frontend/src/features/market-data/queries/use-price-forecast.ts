import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { getPriceForecast, type PriceForecastResponse } from "@/lib/api/predictive-analytics";

export function usePriceForecast(symbol: string, horizonDays: number = 30) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["price-forecast", symbol, horizonDays],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getPriceForecast(symbol, accessToken, { horizon_days: horizonDays });
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 10 * 60 * 1000, // 10 minutes
    gcTime: 30 * 60 * 1000,
  });
}
