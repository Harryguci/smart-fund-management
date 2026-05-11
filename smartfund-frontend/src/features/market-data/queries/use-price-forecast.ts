import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getPriceForecast,
  getAvailableForecastModels,
  type PriceForecastResponse,
} from "@/lib/api/predictive-analytics";

export function usePriceForecast(
  symbol: string,
  horizonDays: number = 30,
  modelType?: string,
) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["price-forecast", symbol, horizonDays, modelType],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getPriceForecast(symbol, accessToken, {
        horizon_days: horizonDays,
        model_type: modelType,
      });
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 10 * 60 * 1000, // 10 minutes
    gcTime: 30 * 60 * 1000,
  });
}

export function useAvailableModels() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["available-forecast-models"],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getAvailableForecastModels(accessToken);
    },
    enabled: Boolean(accessToken),
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
}
