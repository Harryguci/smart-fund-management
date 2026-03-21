"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import {
  getInvestorWalletSummary,
  getInvestorWalletTransactions,
} from "@/lib/api/investor-balances";
import type {
  InvestorWalletSummary,
  InvestorWalletTransactionsFilters,
  InvestorWalletTransactionsResponse,
} from "@/lib/api/investor-balances-types";

export function useInvestorWalletSummary() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorWalletSummary>({
    queryKey: ["investor", "wallet", "summary"],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorWalletSummary(accessToken ?? ""),
  });
}

export function useInvestorWalletTransactions(filters: InvestorWalletTransactionsFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorWalletTransactionsResponse>({
    queryKey: ["investor", "wallet", "transactions", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorWalletTransactions(accessToken ?? "", filters),
  });
}
