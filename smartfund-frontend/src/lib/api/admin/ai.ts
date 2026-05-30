import { apiRequest } from "@/lib/api/http";
import { RAG_QUERY_TIMEOUT_MS } from "@/lib/api/rag-timeout";
import { getClientEnv } from "@/lib/env/client";
import type {
  FlowsForecastResponse,
  FundRagAnswer,
  FundRagQueryContext,
  FundRagDocument,
  LiquidityAlertResponse,
} from "@/lib/api/admin/types";

export async function getFundRagDocuments(
  fundId: string,
  accessToken: string,
): Promise<FundRagDocument[]> {
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/documents`;
  const response = await apiRequest<{ documents: FundRagDocument[] }>(path, {
    accessToken,
  });
  return response.documents;
}

export async function postFundRagDocument(
  fundId: string,
  file: File,
  accessToken: string,
): Promise<FundRagDocument> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/documents`;
  const formData = new FormData();
  formData.append("file", file);

  const response = await fetch(`${baseUrl}${path}`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
    body: formData,
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || `Upload failed: ${response.status}`);
  }
  return response.json();
}

export async function deleteFundRagDocument(
  fundId: string,
  documentId: string,
  accessToken: string,
): Promise<void> {
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/documents/${encodeURIComponent(documentId)}`;
  await apiRequest<void>(path, {
    accessToken,
    method: "DELETE",
  });
}

export async function postFundRagQuery(
  fundId: string,
  question: string,
  accessToken: string,
  context?: FundRagQueryContext,
  conversationId?: string,
  language: string = "vi",
  useWebSearch: boolean = false,
  webSearchFreshness?: string,
  webSearchMaxResults?: number,
): Promise<FundRagAnswer> {
  const path = `/api/rag/v1/funds/${encodeURIComponent(fundId)}/query`;
  return apiRequest<FundRagAnswer>(path, {
    accessToken,
    method: "POST",
    timeoutMs: RAG_QUERY_TIMEOUT_MS,
    body: JSON.stringify({
      question,
      context,
      conversationId,
      language,
      useWebSearch,
      webSearchFreshness,
      webSearchMaxResults,
    }),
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
