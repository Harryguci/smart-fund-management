import { apiRequest } from "@/lib/api/http";
import type {
  FlowsForecastResponse,
  FundRagAnswer,
  FundRagDocument,
  LiquidityAlertResponse,
} from "@/lib/api/admin/types";

export async function getFundRagDocuments(
  fundId: string,
  accessToken: string,
): Promise<FundRagDocument[]> {
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/documents`;
  const response = await apiRequest<{ documents: FundRagDocument[] }>(path, { accessToken });
  return response.documents;
}

export async function postFundRagQuery(
  fundId: string,
  question: string,
  accessToken: string,
): Promise<FundRagAnswer> {
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/query`;
  return apiRequest<FundRagAnswer>(path, {
    accessToken,
    method: "POST",
    body: JSON.stringify({ question }),
  });
}

export async function getFlowsForecast(
  fundId: string,
  horizonDays: number,
  accessToken: string,
): Promise<FlowsForecastResponse> {
  const search = new URLSearchParams();
  search.set("fundId", fundId);
  search.set("horizonDays", String(horizonDays));
  const path = `/api/analytics/v1/flows/forecast?${search.toString()}`;
  return apiRequest<FlowsForecastResponse>(path, { accessToken });
}

export async function getLiquidityAlerts(
  fundId: string,
  accessToken: string,
): Promise<LiquidityAlertResponse> {
  const search = new URLSearchParams();
  search.set("fundId", fundId);
  const path = `/api/analytics/v1/flows/liquidity-alerts?${search.toString()}`;
  return apiRequest<LiquidityAlertResponse>(path, { accessToken });
}

