import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getPriceForecast,
  getFairValueAnalysis,
  getRecommendations,
  getBatchRecommendations,
  runStressTest,
  getForecastHistory,
  type PriceForecastRequest,
  type FairValueRequest,
  type StressTestRequest,
  type PriceForecastResponse,
  type FairValueResponse,
  type Recommendation,
  type StressTestResponse,
} from "@/lib/api/price-forecasting";

export function usePriceForecast(request: PriceForecastRequest, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "price-forecast", request],
    queryFn: () => getPriceForecast(request, accessToken!),
    enabled: Boolean(accessToken) && enabled,
    staleTime: 5 * 60 * 1000, // 5 minutes
    refetchInterval: 10 * 60 * 1000, // 10 minutes
  });
}

export function useFairValueAnalysis(request: FairValueRequest, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "fair-value", request],
    queryFn: () => getFairValueAnalysis(request, accessToken!),
    enabled: Boolean(accessToken) && enabled,
    staleTime: 10 * 60 * 1000, // 10 minutes
  });
}

export function useRecommendations(symbol: string, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "recommendations", symbol],
    queryFn: () => getRecommendations(symbol, accessToken!),
    enabled: Boolean(accessToken) && enabled && Boolean(symbol),
    staleTime: 15 * 60 * 1000, // 15 minutes
  });
}

export function useBatchRecommendations(symbols: string[], enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "recommendations", "batch", symbols],
    queryFn: () => getBatchRecommendations(symbols, accessToken!),
    enabled: Boolean(accessToken) && enabled && symbols.length > 0,
    staleTime: 15 * 60 * 1000, // 15 minutes
  });
}

export function useStressTest() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: StressTestRequest) => runStressTest(request, accessToken!),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["ai-intelligence", "stress-test"] });
    },
  });
}

export function useForecastHistory(symbol: string, limit = 10, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "forecast-history", symbol, limit],
    queryFn: () => getForecastHistory(symbol, accessToken!, { limit }),
    enabled: Boolean(accessToken) && enabled && Boolean(symbol),
    staleTime: 30 * 60 * 1000, // 30 minutes
  });
}

// Hook for real-time forecast updates
export function useRealTimeForecast(symbol: string, horizon = 30) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-intelligence", "real-time-forecast", symbol, horizon],
    queryFn: () =>
      getPriceForecast(
        {
          symbol,
          horizon,
          includeTechnicals: true,
          includeSentiment: true,
          useEnsemble: true,
        },
        accessToken!,
      ),
    enabled: Boolean(accessToken) && Boolean(symbol),
    refetchInterval: 60 * 1000, // 1 minute
    refetchIntervalInBackground: true,
    staleTime: 30 * 1000, // 30 seconds
  });
}