"use client";

import { useSession } from "next-auth/react";
import { useMutation } from "@tanstack/react-query";
import { previewTradingPortfolioValuation } from "@/lib/api/admin/trading";
import type { PortfolioValuationPreview } from "@/lib/api/admin/types";

export function useTradingPortfolioValuationPreviewMutation(portfolioId: string | null) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useMutation<PortfolioValuationPreview, Error>({
    mutationFn: () => previewTradingPortfolioValuation(accessToken ?? "", portfolioId ?? ""),
  });
}

