import { apiRequest } from "@/lib/api/http";

export type PriceForecastPoint = {
  timestamp: string;
  predicted_price: number;
  confidence_lower?: number;
  confidence_upper?: number;
};

export type PriceForecastResponse = {
  symbol: string;
  generated_at: string;
  horizon_days: number;
  current_price: number;
  points: PriceForecastPoint[];
  model_version: string;
  confidence_level: number;
};

/**
 * Fetch price forecast trajectory and confidence intervals.
 * Routes through Gateway to PredictiveAnalyticsService.
 */
export async function getPriceForecast(
  symbol: string,
  accessToken: string,
  params: { horizon_days?: number; include_confidence?: boolean } = {}
): Promise<PriceForecastResponse> {
  const search = new URLSearchParams();
  if (params.horizon_days) search.set("horizon_days", String(params.horizon_days));
  if (params.include_confidence !== undefined) 
    search.set("include_confidence", String(params.include_confidence));
  
  const path = `/api/predictive/api/v1/price/forecast/${encodeURIComponent(symbol)}?${search.toString()}`;
  
  return apiRequest<PriceForecastResponse>(path, { accessToken });
}

export type AnalysisReportResponse = {
  symbol: string;
  generated_at: string;
  content: string;
  metadata?: Record<string, any>;
  forecast_id?: number;
};

/**
 * Fetch the latest AI-generated investment report for a ticker.
 */
export async function getAIAnalysisReport(
  symbol: string,
  accessToken: string,
  forceRefresh: boolean = false
): Promise<AnalysisReportResponse> {
  const path = `/api/predictive/api/v1/analysis/${encodeURIComponent(
    symbol
  )}?force_refresh=${forceRefresh}`;
  return apiRequest<AnalysisReportResponse>(path, { accessToken });
}
