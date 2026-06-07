import { apiRequest } from "@/lib/api/http";
import type { ForecastHorizonTier } from "@/lib/api/predictive-analytics";

// Types
export type PriceForecastRequest = {
  symbol: string;
  horizon?: number;
  horizonTier?: ForecastHorizonTier;
  includeTechnicals?: boolean;
  includeSentiment?: boolean;
  useEnsemble?: boolean;
};

export type PriceForecastPoint = {
  date: string;
  predictedPrice: number;
  confidenceLower: number;
  confidenceUpper: number;
  actualPrice?: number;
};

export type ForecastChartPoint = {
  timestamp: string;
  predicted_price: number;
  confidence_lower?: number | null;
  confidence_upper?: number | null;
  actual_price?: number | null;
};

export type PriceForecastResponse = {
  symbol: string;
  currentPrice: number;
  horizon?: number;
  horizonTier?: ForecastHorizonTier | null;
  predictions: PriceForecastPoint[];
  modelVersion: string;
  generatedAt: string;
  confidenceScore: number;
  modelsUsed: string[];
  modelWeights: Record<string, number>;
  chart_data?: ForecastChartPoint[];
  chart_path?: string | null;
  chart_paths?: string[];
};

export type ForecastHistoryRecord = {
  id: string;
  symbol: string;
  forecast_date: string;
  current_price: number;
  predicted_price: number;
  confidence_lower?: number | null;
  confidence_upper?: number | null;
  model_version: string;
  confidence_score: number;
  models_used: string[];
  model_weights: Record<string, number>;
  created_at: string;
  updated_at: string;
};

export type ForecastHistoryResponse = {
  symbol: string;
  history: ForecastHistoryRecord[];
};

export type FairValueRequest = {
  symbol: string;
  method?: "dcf" | "pe" | "pb" | "ensemble";
  includeSentimentAdjustment?: boolean;
};

export type FairValueResponse = {
  symbol: string;
  currentPrice: number;
  fairValue: number;
  method: string;
  upside: number;
  recommendation: "BUY" | "SELL" | "HOLD";
  confidenceScore: number;
  assumptions: Record<string, unknown>;
  generatedAt: string;
};

export type RecommendationAction =
  | "STRONG BUY"
  | "BUY"
  | "HOLD"
  | "SELL"
  | "STRONG SELL";

export type Recommendation = {
  symbol: string;
  recommendation: RecommendationAction;
  confidence: number;
  targetPrice: number;
  stopLoss?: number;
  takeProfit?: number;
  reasoning: string;
  riskFactors: string[];
  timeHorizon: number;
  generatedAt: string;
};

export type RecommendationHistoryItem = {
  id: string;
  runId?: string | null;
  symbol: string;
  recommendation: RecommendationAction;
  confidenceScore?: number | null;
  currentPrice?: number | null;
  currentMarketPrice?: number | null;
  targetPrice?: number | null;
  stopLossPrice?: number | null;
  takeProfitPrice?: number | null;
  reasoningText?: string | null;
  riskFactors: string[];
  signalAnalysis: Record<string, unknown>;
  dataSources: Record<string, unknown>;
  portfolioWeight?: number | null;
  timeHorizonDays?: number | null;
  recommendationScope?: string | null;
  outcomeStatus?: string | null;
  realizedReturnPct?: number | null;
  sentimentScore?: number | null;
  createdAt: string;
  expiresAt?: string | null;
};

export type RecommendationHistoryResponse = {
  symbol: string;
  currentMarketPrice?: number | null;
  history: RecommendationHistoryItem[];
};

export type RecommendationSettings = {
  isEnabled: boolean;
  schedulerEnabled: boolean;
  schedulerCron: string;
  schedulerTimezone: string;
  universeSymbols: string[];
  forecastHorizonDays: number;
  sentimentLookbackDays: number;
  minConfidenceThreshold: number;
  buyUpsideThresholdPct: number;
  sellDownsideThresholdPct: number;
  strongBuyUpsideThresholdPct: number;
  strongSellDownsideThresholdPct: number;
  positiveForecastThresholdPct: number;
  negativeForecastThresholdPct: number;
  stopLossPct: number;
  takeProfitPct: number;
  recommendationExpiryDays: number;
  maxPortfolioWeightForBuy: number;
  allowHoldRecommendations: boolean;
};

export type RecommendationRun = {
  id: string;
  tenantId: string;
  triggerType: string;
  status: string;
  symbols: string[];
  generatedCount: number;
  errorText?: string | null;
  createdAt?: string | null;
  startedAt?: string | null;
  completedAt?: string | null;
};

export type RecommendationRunRequest = {
  symbols: string[];
  triggerType?: string;
};

export type RecommendationRunExecutionResponse = {
  run: RecommendationRun;
  recommendations: Recommendation[];
};

export type RecommendationRunsResponse = {
  runs: RecommendationRun[];
};

export type RecommendationQueueResponse = {
  taskId: string;
  status: string;
  tenantId?: string | null;
  symbols?: string[];
};

export type RecommendationTaskStatus = {
  taskId: string;
  state: string;
  result?: unknown;
};

export type StressTestRequest = {
  portfolioHoldings: Array<{
    symbol: string;
    quantity: number;
    avgCost: number;
  }>;
  scenarios?: Array<{
    name: string;
    marketShock: number;
    sectorShocks?: Record<string, number>;
  }>;
};

export type StressTestScenarioResult = {
  scenarioName: string;
  portfolioValueBefore: number;
  portfolioValueAfter: number;
  loss: number;
  lossPercent: number;
  var95?: number;
  worstCaseLoss?: number;
  holdingsImpact: Array<{
    symbol: string;
    valueBefore: number;
    valueAfter: number;
    loss: number;
    lossPercent: number;
  }>;
};

export type StressTestResponse = {
  scenarios: StressTestScenarioResult[];
  currentPortfolioValue: number;
  totalRiskExposure: number;
  recommendations: string[];
  generatedAt: string;
};

// API Functions
const FORECAST_BASE_PATH = "/api/ai-intelligence/price-forecasting/v1";
const AI_REQUEST_TIMEOUT_MS = 30 * 60 * 1000;

type RawForecastPoint = {
  date?: string;
  timestamp?: string;
  predicted_price?: number;
  predictedPrice?: number;
  confidence_lower?: number | null;
  confidenceLower?: number | null;
  confidence_upper?: number | null;
  confidenceUpper?: number | null;
  actual_price?: number | null;
  actualPrice?: number | null;
};

type RawPriceForecastResponse = {
  symbol?: string;
  current_price?: number;
  currentPrice?: number;
  horizon?: number;
  horizon_tier?: ForecastHorizonTier | null;
  horizonTier?: ForecastHorizonTier | null;
  predictions?: RawForecastPoint[];
  model_version?: string;
  modelVersion?: string;
  generated_at?: string;
  generatedAt?: string;
  confidence_score?: number;
  confidenceScore?: number;
  models_used?: string[];
  modelsUsed?: string[];
  model_weights?: Record<string, number>;
  modelWeights?: Record<string, number>;
  chart_data?: ForecastChartPoint[];
  chart_path?: string | null;
  chart_paths?: string[];
};

/** Normalize snake_case or camelCase forecast API payloads into frontend types. */
export function normalizePriceForecastResponse(
  raw: RawPriceForecastResponse,
): PriceForecastResponse {
  const rawPoints = raw.predictions ?? [];
  return {
    symbol: raw.symbol ?? "",
    currentPrice: raw.currentPrice ?? raw.current_price ?? 0,
    horizon: raw.horizon,
    horizonTier: raw.horizonTier ?? raw.horizon_tier ?? null,
    predictions: rawPoints.map((point) => {
      const predictedPrice = point.predictedPrice ?? point.predicted_price ?? 0;
      return {
        date: point.date ?? point.timestamp ?? "",
        predictedPrice,
        confidenceLower:
          point.confidenceLower ??
          point.confidence_lower ??
          predictedPrice * 0.95,
        confidenceUpper:
          point.confidenceUpper ??
          point.confidence_upper ??
          predictedPrice * 1.05,
        actualPrice: point.actualPrice ?? point.actual_price ?? undefined,
      };
    }),
    modelVersion: raw.modelVersion ?? raw.model_version ?? "unknown",
    generatedAt: raw.generatedAt ?? raw.generated_at ?? new Date().toISOString(),
    confidenceScore: raw.confidenceScore ?? raw.confidence_score ?? 0,
    modelsUsed: raw.modelsUsed ?? raw.models_used ?? [],
    modelWeights: raw.modelWeights ?? raw.model_weights ?? {},
    chart_data: raw.chart_data,
    chart_path: raw.chart_path,
    chart_paths: raw.chart_paths,
  };
}

export async function getPriceForecast(
  request: PriceForecastRequest,
  accessToken: string,
): Promise<PriceForecastResponse> {
  const path = `${FORECAST_BASE_PATH}/forecast/price`;
  const raw = await apiRequest<RawPriceForecastResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
  return normalizePriceForecastResponse(raw);
}

export async function getFairValueAnalysis(
  request: FairValueRequest,
  accessToken: string,
): Promise<FairValueResponse> {
  const path = `${FORECAST_BASE_PATH}/valuation/fair-value`;
  return apiRequest<FairValueResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getRecommendations(
  symbol: string,
  accessToken: string,
): Promise<Recommendation> {
  const path = `${FORECAST_BASE_PATH}/recommendations/${encodeURIComponent(symbol)}/frontend`;
  return apiRequest<Recommendation>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getBatchRecommendations(
  symbols: string[],
  accessToken: string,
): Promise<Recommendation[]> {
  const normalized = Array.from(
    new Set(symbols.map((symbol) => symbol.trim().toUpperCase()).filter(Boolean)),
  );
  return Promise.all(
    normalized.map((symbol) => getRecommendations(symbol, accessToken)),
  );
}

export async function runStressTest(
  request: StressTestRequest,
  accessToken: string,
): Promise<StressTestResponse> {
  const path = `${FORECAST_BASE_PATH}/stress-test/portfolio`;
  return apiRequest<StressTestResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getForecastHistory(
  symbol: string,
  accessToken: string,
  params: { limit?: number } = {},
): Promise<ForecastHistoryResponse> {
  const search = new URLSearchParams();
  if (params.limit) search.set("limit", String(params.limit));
  const path = `${FORECAST_BASE_PATH}/forecast/price/${encodeURIComponent(symbol)}/history?${search.toString()}`;
  return apiRequest<ForecastHistoryResponse>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

// ─────────────────────────────────────────────
//  Multi-Horizon Forecast (PriceForecastingService)
// ─────────────────────────────────────────────

export type MultiHorizonForecastResponse = {
  symbol: string;
  generatedAt: string;
  tiers: Partial<Record<ForecastHorizonTier, PriceForecastResponse>>;
};

export async function getPfsMultiHorizonForecast(
  request: { symbol: string; useEnsemble?: boolean; includeSentiment?: boolean },
  accessToken: string,
): Promise<MultiHorizonForecastResponse> {
  const path = `${FORECAST_BASE_PATH}/forecast/price/multi`;
  return apiRequest<MultiHorizonForecastResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getRecommendationHistory(
  symbol: string,
  accessToken: string,
  params: { days?: number } = {},
): Promise<RecommendationHistoryResponse> {
  const search = new URLSearchParams();
  if (params.days) search.set("days", String(params.days));
  const path = `${FORECAST_BASE_PATH}/recommendations/${encodeURIComponent(symbol)}/history?${search.toString()}`;
  return apiRequest<RecommendationHistoryResponse>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getRecommendationSettings(
  accessToken: string,
): Promise<RecommendationSettings> {
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/settings`;
  return apiRequest<RecommendationSettings>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function updateRecommendationSettings(
  payload: RecommendationSettings,
  accessToken: string,
): Promise<RecommendationSettings> {
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/settings`;
  return apiRequest<RecommendationSettings>(path, {
    accessToken,
    method: "PUT",
    body: JSON.stringify(payload),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function executeRecommendationRun(
  payload: RecommendationRunRequest,
  accessToken: string,
): Promise<RecommendationRunExecutionResponse> {
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/runs/execute`;
  return apiRequest<RecommendationRunExecutionResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function queueRecommendationRun(
  payload: RecommendationRunRequest,
  accessToken: string,
): Promise<RecommendationQueueResponse> {
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/runs/queue`;
  return apiRequest<RecommendationQueueResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getRecommendationRuns(
  accessToken: string,
  params: { limit?: number } = {},
): Promise<RecommendationRunsResponse> {
  const search = new URLSearchParams();
  if (params.limit) search.set("limit", String(params.limit));
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/runs?${search.toString()}`;
  return apiRequest<RecommendationRunsResponse>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}

export async function getRecommendationTaskStatus(
  taskId: string,
  accessToken: string,
): Promise<RecommendationTaskStatus> {
  const path = `${FORECAST_BASE_PATH}/recommendations/admin/runs/tasks/${encodeURIComponent(taskId)}`;
  return apiRequest<RecommendationTaskStatus>(path, {
    accessToken,
    timeoutMs: AI_REQUEST_TIMEOUT_MS,
  });
}
