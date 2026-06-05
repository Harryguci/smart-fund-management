import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getPriceForecast,
  getMultiHorizonForecast,
  getAvailableForecastModels,
  type ForecastHorizonTier,
  type PriceForecastResponse,
  type MultiHorizonForecastResponse,
} from "@/lib/api/predictive-analytics";
import { HORIZON_DAYS_BY_TIER } from "../constants/forecast-horizons";

export function usePriceForecast(
  symbol: string,
  options: {
    horizonDays?: number;
    horizonTier?: ForecastHorizonTier;
    modelType?: string;
  } = {},
) {
  const { horizonDays = 30, horizonTier, modelType } = options;
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const tier = horizonTier ?? (horizonDays === 7 ? "short" : horizonDays === 90 ? "long" : horizonDays === 30 ? "medium" : undefined);
  const resolvedDays = tier ? HORIZON_DAYS_BY_TIER[tier] : horizonDays;

  return useQuery({
    queryKey: ["pas-price-forecast", symbol, tier ?? resolvedDays, modelType],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getPriceForecast(symbol, accessToken, {
        horizon_days: resolvedDays,
        horizon_tier: tier,
        model_type: modelType,
      });
    },
    enabled: Boolean(symbol && accessToken),
    staleTime: 10 * 60 * 1000,
    gcTime: 30 * 60 * 1000,
  });
}

export function useMultiHorizonForecast(symbol: string, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<MultiHorizonForecastResponse>({
    queryKey: ["pas-multi-horizon-forecast", symbol],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getMultiHorizonForecast(symbol, accessToken);
    },
    enabled: Boolean(symbol && accessToken && enabled),
    staleTime: 10 * 60 * 1000,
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
    staleTime: 5 * 60 * 1000,
  });
}

export type { PriceForecastResponse, MultiHorizonForecastResponse, ForecastHorizonTier };
