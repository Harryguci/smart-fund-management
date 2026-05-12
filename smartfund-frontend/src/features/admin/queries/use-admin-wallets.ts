import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  adjustAdminInvestorWallet,
  getAdminInvestorWalletSummary,
  getAdminInvestorWalletTransactions,
} from "@/lib/api/admin/wallets";
import type {
  InvestorWalletAdjustmentRequest,
  InvestorWalletAdjustmentResponse,
  InvestorWalletSummary,
  InvestorWalletTransactionsFilters,
  InvestorWalletTransactionsResponse,
} from "@/lib/api/investor-balances-types";

export function useAdminInvestorWalletSummary(investorId?: string) {
  const { data: session } = useSession();

  return useQuery<InvestorWalletSummary>({
    queryKey: ["adminInvestorWalletSummary", investorId],
    queryFn: () => getAdminInvestorWalletSummary(session?.accessToken as string, investorId!),
    enabled: !!investorId && !!session?.accessToken,
  });
}

export function useAdminInvestorWalletTransactions(
  investorId?: string,
  filters: InvestorWalletTransactionsFilters = {},
) {
  const { data: session } = useSession();

  return useQuery<InvestorWalletTransactionsResponse>({
    queryKey: ["adminInvestorWalletTransactions", investorId, filters],
    queryFn: () => getAdminInvestorWalletTransactions(session?.accessToken as string, investorId!, filters),
    enabled: !!investorId && !!session?.accessToken,
  });
}

export function useAdminInvestorWalletAdjustmentMutation(investorId?: string) {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation<InvestorWalletAdjustmentResponse, Error, InvestorWalletAdjustmentRequest>({
    mutationFn: (request) => adjustAdminInvestorWallet(session?.accessToken as string, investorId!, request),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["adminInvestorWalletSummary", investorId] });
      queryClient.invalidateQueries({ queryKey: ["adminInvestorWalletTransactions", investorId] });
    },
  });
}
