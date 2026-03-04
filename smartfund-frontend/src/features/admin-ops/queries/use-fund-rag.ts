"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  getFundRagDocuments,
  postFundRagQuery,
} from "@/lib/api/admin/ai";
import type { FundRagAnswer, FundRagDocument } from "@/lib/api/admin/types";

export function useFundRagDocuments(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FundRagDocument[]>({
    queryKey: ["admin", "ai", "fund-rag-documents", fundId],
    enabled: Boolean(accessToken && fundId),
    queryFn: () => getFundRagDocuments(fundId ?? "", accessToken ?? ""),
  });
}

export function useFundRagQuery(fundId: string | undefined) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useMutation({
    mutationKey: ["admin", "ai", "fund-rag-query", fundId],
    mutationFn: async (question: string): Promise<FundRagAnswer> => {
      return postFundRagQuery(fundId ?? "", question, accessToken ?? "");
    },
  });
}

