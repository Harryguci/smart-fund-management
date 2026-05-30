import { apiRequest } from "@/lib/api/http";
import { RAG_QUERY_TIMEOUT_MS } from "@/lib/api/rag-timeout";
import { getClientEnv } from "@/lib/env/client";
import type {
  FundRagAnswer,
  FundRagDocument,
  FundRagQueryContext,
} from "@/lib/api/rag-types";

function investorFundPath(fundId: string, suffix: string): string {
  return `/api/rag/v1/investor/funds/${encodeURIComponent(fundId)}${suffix}`;
}

export async function getInvestorRagDocuments(
  fundId: string,
  accessToken: string,
): Promise<FundRagDocument[]> {
  const response = await apiRequest<{ documents: FundRagDocument[] }>(
    investorFundPath(fundId, "/documents"),
    { accessToken },
  );
  return response.documents;
}

export async function postInvestorRagDocument(
  fundId: string,
  file: File,
  accessToken: string,
): Promise<FundRagDocument> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const formData = new FormData();
  formData.append("file", file);

  const response = await fetch(`${baseUrl}${investorFundPath(fundId, "/documents")}`, {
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

export async function deleteInvestorRagDocument(
  fundId: string,
  documentId: string,
  accessToken: string,
): Promise<void> {
  await apiRequest<void>(investorFundPath(fundId, `/documents/${encodeURIComponent(documentId)}`), {
    accessToken,
    method: "DELETE",
  });
}

export async function postInvestorRagQuery(
  fundId: string,
  question: string,
  accessToken: string,
  context?: FundRagQueryContext,
  conversationId?: string,
  language: string = "vi",
): Promise<FundRagAnswer> {
  return apiRequest<FundRagAnswer>(investorFundPath(fundId, "/query"), {
    accessToken,
    method: "POST",
    timeoutMs: RAG_QUERY_TIMEOUT_MS,
    body: JSON.stringify({
      question,
      context,
      conversationId,
      language,
      useWebSearch: false,
    }),
  });
}
