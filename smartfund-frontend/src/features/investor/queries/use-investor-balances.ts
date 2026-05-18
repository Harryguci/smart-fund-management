"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  createInvestorCertificateIssuance,
  createInvestorCertificateRedemption,
  getInvestorFundSummaries,
  getInvestorCertificateMovements,
  getInvestorCertificatePosition,
  getInvestorCertificatePositionsAllFunds,
  getInvestorWalletSummary,
  getInvestorWalletTransactions,
  submitInvestorCertificateRequest,
} from "@/lib/api/investor-balances";
import type {
  InvestorCertificateIssueRedeemRequest,
  InvestorCertificateMovement,
  InvestorCertificatePosition,
  InvestorCertificateRequestSubmit,
  InvestorFundSummary,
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

export function useInvestorFundSummaries() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorFundSummary[]>({
    queryKey: ["investor", "funds", "summary"],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorFundSummaries(accessToken ?? ""),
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

export function useInvestorCertificatePosition(fundId: string = "default-fund") {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorCertificatePosition>({
    queryKey: ["investor", "certificates", "position", fundId],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorCertificatePosition(accessToken ?? "", fundId),
  });
}

export function useInvestorCertificatePositionsAllFunds() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorCertificatePosition[]>({
    queryKey: ["investor", "certificates", "positions", "all"],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorCertificatePositionsAllFunds(accessToken ?? ""),
  });
}

export function useInvestorCertificateMovements(options: { fundId?: string; page?: number; pageSize?: number } = {}) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<InvestorCertificateMovement[]>({
    queryKey: ["investor", "certificates", "movements", options],
    enabled: Boolean(accessToken),
    queryFn: () => getInvestorCertificateMovements(accessToken ?? "", options),
  });
}

export function useCreateInvestorCertificateIssuance() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: InvestorCertificateIssueRedeemRequest) =>
      createInvestorCertificateIssuance((session?.accessToken as string) ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["investor", "certificates"] });
    },
  });
}

export function useCreateInvestorCertificateRedemption() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: InvestorCertificateIssueRedeemRequest) =>
      createInvestorCertificateRedemption((session?.accessToken as string) ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["investor", "certificates"] });
    },
  });
}

export function useSubmitInvestorCertificateRequest() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: InvestorCertificateRequestSubmit) =>
      submitInvestorCertificateRequest((session?.accessToken as string) ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["investor", "certificates"] });
    },
  });
}
