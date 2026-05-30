"use client";

import { useMutation, useQuery } from "@tanstack/react-query";
import {
  fetchPublicRagFundsClient,
  postPublicRagQuery,
} from "@/lib/api/public-rag";
import type { FundRagAnswer, FundRagQueryContext } from "@/lib/api/rag-types";

export function useGuestRagFunds(enabled = true, pollWhenEmpty = false) {
  return useQuery({
    queryKey: ["public", "rag", "funds"],
    enabled,
    queryFn: fetchPublicRagFundsClient,
    staleTime: 30_000,
    refetchInterval: (query) => {
      if (!pollWhenEmpty) return false;
      const count = query.state.data?.length ?? 0;
      return count === 0 ? 8_000 : false;
    },
  });
}

export function useGuestRagQuery(fundId: string | undefined) {
  return useMutation({
    mutationKey: ["public", "rag", "query", fundId],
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
      return postPublicRagQuery(
        fundId ?? "",
        question,
        conversationId,
        language ?? "vi",
        context,
      );
    },
  });
}
