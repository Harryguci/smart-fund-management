import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { getServerEnv } from "@/lib/env/server";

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

async function publicGet<T>(path: string): Promise<T> {
  const env = getServerEnv();
  const response = await fetch(`${env.NEXT_PUBLIC_API_URL}${path}`, {
    headers: buildApiFetchHeaders(env.NEXT_PUBLIC_API_URL),
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`Public RAG request failed: ${response.status}`);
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
