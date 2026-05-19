import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useEffect, useMemo } from "react";
import { useSession } from "next-auth/react";
import {
  initiateDeposit,
  getTransactionStatus,
  getPendingManualDeposits,
  confirmManualDeposit,
  rejectManualDeposit,
  getAdminDepositHistory,
  getMyDeposits,
  recordOfflineDeposit,
} from "@/lib/api/payment";
import type { AdminDepositsQuery } from "@/lib/api/payment";
import {
  ManualDepositReviewRequest,
  MyDepositsQuery,
  PaymentRequestDto,
  PaymentStatus,
  RecordOfflineDepositRequest,
} from "@/lib/api/payment-types";

export function useInitiateDeposit() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: PaymentRequestDto) =>
      initiateDeposit(data, session?.accessToken as string),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["myDeposits"] });
      queryClient.invalidateQueries({ queryKey: ["paymentTransactions"] });
    },
  });
}

export function usePaymentTransactionStatus(transactionId?: string, enabled: boolean = true) {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  const statusQuery = useQuery({
    queryKey: ["paymentTransaction", transactionId],
    queryFn: () => getTransactionStatus(transactionId!, session?.accessToken as string),
    enabled: !!transactionId && !!session?.accessToken && enabled,
    // Automatically refetch every 5 seconds if enabled is true (for polling)
    refetchInterval: (query) => {
      if (!enabled) return false;
      const status = query.state.data?.status;
      if (
        status === PaymentStatus.Completed ||
        status === PaymentStatus.Failed ||
        status === PaymentStatus.Cancelled
      ) {
        return false;
      }
      return 5000;
    },
  });

  useEffect(() => {
    if (statusQuery.data?.status === PaymentStatus.Completed) {
      void queryClient.invalidateQueries({ queryKey: ["investor", "wallet"] });
    }
  }, [statusQuery.data?.status, queryClient]);

  return statusQuery;
}

export function usePendingManualDeposits(limit: number = 50) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["adminPendingManualDeposits", limit],
    queryFn: () => getPendingManualDeposits(session?.accessToken as string, limit),
    enabled: !!session?.accessToken,
    refetchInterval: 10000,
  });
}

export function useConfirmManualDeposit() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ transactionId, payload }: { transactionId: string; payload: ManualDepositReviewRequest }) =>
      confirmManualDeposit(transactionId, payload, session?.accessToken as string),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["adminPendingManualDeposits"] });
      queryClient.invalidateQueries({ queryKey: ["adminDepositHistory"] });
    },
  });
}

export function useRejectManualDeposit() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ transactionId, payload }: { transactionId: string; payload: ManualDepositReviewRequest }) =>
      rejectManualDeposit(transactionId, payload, session?.accessToken as string),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["adminPendingManualDeposits"] });
      queryClient.invalidateQueries({ queryKey: ["adminDepositHistory"] });
    },
  });
}

export function useRecordOfflineDeposit() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: RecordOfflineDepositRequest) =>
      recordOfflineDeposit(payload, session?.accessToken as string),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["adminPendingManualDeposits"] });
      queryClient.invalidateQueries({ queryKey: ["adminDepositHistory"] });
    },
  });
}

export function useAdminDepositHistory(query: AdminDepositsQuery = {}, enabled: boolean = true) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["adminDepositHistory", query],
    queryFn: () => getAdminDepositHistory(session?.accessToken as string, query),
    enabled: !!session?.accessToken && enabled,
    refetchInterval: enabled ? 15000 : false,
  });
}

export function useMyDeposits(query: MyDepositsQuery = {}, enabled: boolean = true) {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  const depositsQuery = useQuery({
    queryKey: ["myDeposits", query],
    queryFn: () => getMyDeposits(session?.accessToken as string, query),
    enabled: !!session?.accessToken && enabled,
    refetchInterval: (q) => {
      const hasNonTerminal = (q.state.data ?? []).some(
        (item) =>
          item.status !== PaymentStatus.Completed &&
          item.status !== PaymentStatus.Failed &&
          item.status !== PaymentStatus.Cancelled
      );
      return hasNonTerminal ? 5000 : 15000;
    },
  });

  const depositStatusFingerprint = useMemo(
    () => (depositsQuery.data ?? []).map((d) => `${d.transactionId}:${d.status}`).join("|"),
    [depositsQuery.data]
  );

  useEffect(() => {
    if (!depositStatusFingerprint) return;
    void queryClient.invalidateQueries({ queryKey: ["investor", "wallet"] });
  }, [depositStatusFingerprint, queryClient]);

  return depositsQuery;
}
