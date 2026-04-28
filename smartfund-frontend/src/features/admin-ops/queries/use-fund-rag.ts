"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  getFundRagDocuments,
  postFundRagDocument,
  postFundRagQuery,
  deleteFundRagDocument,
} from "@/lib/api/admin/ai";
import type {
  FundRagAnswer,
  FundRagDocument,
  FundRagQueryContext,
} from "@/lib/api/admin/types";

export function useFundRagDocuments(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FundRagDocument[]>({
    queryKey: ["admin", "ai", "fund-rag-documents", fundId],
    enabled: Boolean(accessToken && fundId),
    queryFn: () => getFundRagDocuments(fundId ?? "", accessToken ?? ""),
    refetchInterval: (query) => {
      const docs = query.state.data;
      return docs?.some((doc) => doc.status === "processing") ? 4000 : false;
    },
  });
}

export function useFundRagQuery(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useMutation({
    mutationKey: ["admin", "ai", "fund-rag-query", fundId],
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
      return postFundRagQuery(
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

export function useFundRagDelete(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["admin", "ai", "fund-rag-delete", fundId],
    mutationFn: async (documentId: string): Promise<void> => {
      return deleteFundRagDocument(fundId ?? "", documentId, accessToken ?? "");
    },
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "ai", "fund-rag-documents", fundId],
      });
    },
  });
}

export function useFundRagUpload(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["admin", "ai", "fund-rag-upload", fundId],
    mutationFn: async (file: File): Promise<FundRagDocument> => {
      return postFundRagDocument(fundId ?? "", file, accessToken ?? "");
    },
    onSuccess: () => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "ai", "fund-rag-documents", fundId],
      });
    },
  });
}
