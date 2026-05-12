import { apiRequest } from "@/lib/api/http";

// Types
export type PriceForecastRequest = {
  symbol: string;
  horizon?: number;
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

export type Recommendation = {
  symbol: string;
  recommendation: "BUY" | "SELL" | "HOLD";
  confidence: number;
  targetPrice: number;
  stopLoss?: number;
  reasoning: string;
  riskFactors: string[];
  timeHorizon: number;
  generatedAt: string;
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

export async function getPriceForecast(
  request: PriceForecastRequest,
  accessToken: string,
): Promise<PriceForecastResponse> {
  const path = `${FORECAST_BASE_PATH}/forecast/price`;
  return apiRequest<PriceForecastResponse>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify(request),
  });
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
  });
}

export async function getRecommendations(
  symbol: string,
  accessToken: string,
): Promise<Recommendation> {
  const path = `${FORECAST_BASE_PATH}/recommendations/${encodeURIComponent(symbol)}`;
  return apiRequest<Recommendation>(path, { accessToken });
}

export async function getBatchRecommendations(
  symbols: string[],
  accessToken: string,
): Promise<Recommendation[]> {
  const search = new URLSearchParams();
  search.set("symbols", symbols.join(","));
  const path = `${FORECAST_BASE_PATH}/recommendations?${search.toString()}`;
  return apiRequest<Recommendation[]>(path, { accessToken });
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
  });
}

export async function getForecastHistory(
  symbol: string,
  accessToken: string,
  params: { limit?: number } = {},
): Promise<PriceForecastResponse[]> {
  const search = new URLSearchParams();
  if (params.limit) search.set("limit", String(params.limit));
  const path = `${FORECAST_BASE_PATH}/forecast/${encodeURIComponent(symbol)}/history?${search.toString()}`;
  return apiRequest<PriceForecastResponse[]>(path, { accessToken });
}
