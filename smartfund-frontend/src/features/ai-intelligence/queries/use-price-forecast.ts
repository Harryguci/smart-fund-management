import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getPriceForecast,
  getFairValueAnalysis,
  getRecommendations,
  getBatchRecommendations,
  getRecommendationHistory,
  getRecommendationRuns,
  getRecommendationSettings,
  getRecommendationTaskStatus,
  runStressTest,
  executeRecommendationRun,
  queueRecommendationRun,
  getForecastHistory,
  updateRecommendationSettings,
  type PriceForecastRequest,
  type FairValueRequest,
  type RecommendationHistoryResponse,
  type RecommendationQueueResponse,
  type RecommendationRunExecutionResponse,
  type RecommendationRunsResponse,
  type RecommendationSettings,
  type RecommendationTaskStatus,
  type RecommendationRunRequest,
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

export function useRecommendationHistory(symbol: string, days = 30, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<RecommendationHistoryResponse>({
    queryKey: ["ai-intelligence", "recommendation-history", symbol, days],
    queryFn: () => getRecommendationHistory(symbol, accessToken!, { days }),
    enabled: Boolean(accessToken) && enabled && Boolean(symbol),
    staleTime: 5 * 60 * 1000,
  });
}

export function useRecommendationSettings(enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<RecommendationSettings>({
    queryKey: ["ai-intelligence", "recommendations", "admin-settings"],
    queryFn: () => getRecommendationSettings(accessToken!),
    enabled: Boolean(accessToken) && enabled,
    staleTime: 60 * 1000,
  });
}

export function useUpdateRecommendationSettings() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: RecommendationSettings) =>
      updateRecommendationSettings(payload, accessToken!),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["ai-intelligence", "recommendations", "admin-settings"],
      });
    },
  });
}

export function useRecommendationRuns(limit = 20, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<RecommendationRunsResponse>({
    queryKey: ["ai-intelligence", "recommendations", "runs", limit],
    queryFn: () => getRecommendationRuns(accessToken!, { limit }),
    enabled: Boolean(accessToken) && enabled,
    staleTime: 30 * 1000,
    refetchInterval: 60 * 1000,
  });
}

export function useExecuteRecommendationRun() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation<RecommendationRunExecutionResponse, Error, RecommendationRunRequest>({
    mutationFn: (payload) => executeRecommendationRun(payload, accessToken!),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["ai-intelligence", "recommendations", "runs"],
      });
    },
  });
}

export function useQueueRecommendationRun() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation<RecommendationQueueResponse, Error, RecommendationRunRequest>({
    mutationFn: (payload) => queueRecommendationRun(payload, accessToken!),
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["ai-intelligence", "recommendations", "runs"],
      });
    },
  });
}

export function useRecommendationTaskStatus(taskId?: string, enabled = true) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<RecommendationTaskStatus>({
    queryKey: ["ai-intelligence", "recommendations", "task", taskId],
    queryFn: () => getRecommendationTaskStatus(taskId!, accessToken!),
    enabled: Boolean(accessToken) && enabled && Boolean(taskId),
    staleTime: 0,
    refetchInterval: (query) => {
      const state = query.state.data?.state;
      return state === "SUCCESS" || state === "FAILURE" ? false : 5_000;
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
