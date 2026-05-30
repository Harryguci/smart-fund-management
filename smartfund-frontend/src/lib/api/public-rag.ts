import { getApiBaseUrl } from "@/lib/api/base-url";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { apiRequest } from "@/lib/api/http";
import { RAG_QUERY_TIMEOUT_MS } from "@/lib/api/rag-timeout";
import { getClientEnv } from "@/lib/env/client";
import type { FundRagAnswer, FundRagQueryContext } from "@/lib/api/rag-types";

export type PublicRagStats = {
  agentName: string;
  version: string;
  aiReady: boolean;
  indexedDocuments: number;
  indexedFunds: number;
  totalQueries: number;
  queriesToday: number;
};

export type PublicRagAgentCard = {
  title?: string;
  version?: string;
  capabilities?: Array<{
    id: string;
    description: string;
    http?: {
      method?: string;
      path?: string;
    };
  }>;
};

export type PublicRagFund = {
  fundId: string;
  documentCount: number;
};

export type PublicRagFundsResponse = {
  funds: PublicRagFund[];
};

async function publicGet<T>(path: string): Promise<T> {
  const baseUrl = getApiBaseUrl();
  const response = await fetch(`${baseUrl}${path}`, {
    headers: buildApiFetchHeaders(baseUrl),
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`Public chatbot request failed: ${response.status}`);
  }

  return response.json() as Promise<T>;
}

export async function getPublicRagStats(): Promise<PublicRagStats | null> {
  try {
    return await publicGet<PublicRagStats>("/api/rag/v1/public/stats");
  } catch {
    return null;
  }
}

export async function getPublicRagAgentCard(): Promise<PublicRagAgentCard | null> {
  try {
    return await publicGet<PublicRagAgentCard>("/api/rag/v1/agent-card.json");
  } catch {
    return null;
  }
}

export async function getPublicRagFunds(): Promise<PublicRagFund[]> {
  try {
    const response = await publicGet<PublicRagFundsResponse>("/api/rag/v1/public/funds");
    return response.funds ?? [];
  } catch {
    return [];
  }
}

export async function postPublicRagQuery(
  fundId: string,
  question: string,
  conversationId?: string,
  language: string = "vi",
  context?: FundRagQueryContext,
): Promise<FundRagAnswer> {
  return apiRequest<FundRagAnswer>("/api/rag/v1/public/query", {
    method: "POST",
    timeoutMs: RAG_QUERY_TIMEOUT_MS,
    body: JSON.stringify({
      fundId,
      question,
      conversationId,
      language,
      context,
    }),
  });
}

/** Client-side fetch for guest funds (browser). */
export async function fetchPublicRagFundsClient(): Promise<PublicRagFund[]> {
  const env = getClientEnv();
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}/api/rag/v1/public/funds`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });
  if (!response.ok) {
    return [];
  }
  const data = (await response.json()) as PublicRagFundsResponse;
  return data.funds ?? [];
}
