"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  deleteInvestorRagDocument,
  getInvestorRagDocuments,
  postInvestorRagDocument,
  postInvestorRagQuery,
} from "@/lib/api/investor-rag";
import type {
  FundRagAnswer,
  FundRagDocument,
  FundRagQueryContext,
} from "@/lib/api/rag-types";

export function useInvestorRagDocuments(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FundRagDocument[]>({
    queryKey: ["investor", "rag", "documents", fundId],
    enabled: Boolean(accessToken && fundId),
    queryFn: () => getInvestorRagDocuments(fundId ?? "", accessToken ?? ""),
    refetchInterval: (query) => {
      const docs = query.state.data;
      return docs?.some((doc) => doc.status === "processing") ? 4000 : false;
    },
  });
}

export function useInvestorRagQuery(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useMutation({
    mutationKey: ["investor", "rag", "query", fundId],
    mutationFn: async ({
      question,
      context,
      conversationId,
      language,
    }: {
      question: string;
      context?: FundRagQueryContext;
      conversationId?: string;
      language?: string;
    }): Promise<FundRagAnswer> => {
      return postInvestorRagQuery(
        fundId ?? "",
        question,
        accessToken ?? "",
        context,
        conversationId,
        language,
      );
    },
  });
}

export function useInvestorRagDelete(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["investor", "rag", "delete", fundId],
    mutationFn: async (documentId: string): Promise<void> => {
      return deleteInvestorRagDocument(fundId ?? "", documentId, accessToken ?? "");
    },
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["investor", "rag", "documents", fundId],
      });
    },
  });
}

export function useInvestorRagUpload(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["investor", "rag", "upload", fundId],
    mutationFn: async (file: File): Promise<FundRagDocument> => {
      return postInvestorRagDocument(fundId ?? "", file, accessToken ?? "");
    },
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["investor", "rag", "documents", fundId],
      });
    },
  });
}
