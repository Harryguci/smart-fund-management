"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  approveCertificateRequest,
  createCertificateRequest,
  executeCertificateRequest,
  getAdminCertificateMovements,
  getAdminCertificatePosition,
  getCertificateLedgerReconciliation,
  getCertificateRequests,
  getFundCertificateCapTable,
  rejectCertificateRequest,
  type AdminCertificateCreateRequestPayload,
  type AdminCertificateDecisionPayload,
  type AdminCertificateRequestsFilters,
} from "@/lib/api/admin/certificates";

export function useAdminCertificateRequests(filters: AdminCertificateRequestsFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["admin", "funds", "certificates", "requests", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getCertificateRequests(accessToken ?? "", filters),
    refetchInterval: (query) => {
      const hasPendingWorkflow = (query.state.data ?? []).some(
        (item) => item.status === "Submitted" || item.status === "Approved"
      );
      return hasPendingWorkflow ? 5000 : 15000;
    },
  });
}

export function useCreateAdminCertificateRequest() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: AdminCertificateCreateRequestPayload) =>
      createCertificateRequest((session?.accessToken as string) ?? "", payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "certificates"] });
    },
  });
}

export function useApproveAdminCertificateRequest() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ requestId, payload }: { requestId: string; payload: AdminCertificateDecisionPayload }) =>
      approveCertificateRequest((session?.accessToken as string) ?? "", requestId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "certificates"] });
    },
  });
}

export function useRejectAdminCertificateRequest() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ requestId, payload }: { requestId: string; payload: AdminCertificateDecisionPayload }) =>
      rejectCertificateRequest((session?.accessToken as string) ?? "", requestId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "certificates"] });
    },
  });
}

export function useExecuteAdminCertificateRequest() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ requestId, payload }: { requestId: string; payload: AdminCertificateDecisionPayload }) =>
      executeCertificateRequest((session?.accessToken as string) ?? "", requestId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "certificates"] });
    },
  });
}

export function useAdminCertificatePosition(investorId?: string, fundId: string = "default-fund") {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["admin", "funds", "certificates", "position", investorId, fundId],
    enabled: Boolean(accessToken && investorId),
    queryFn: () => getAdminCertificatePosition(accessToken ?? "", investorId!, fundId),
  });
}

export function useAdminCertificateMovements(investorId?: string, fundId: string = "default-fund", page: number = 1, pageSize: number = 20) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["admin", "funds", "certificates", "movements", investorId, fundId, page, pageSize],
    enabled: Boolean(accessToken && investorId),
    queryFn: () => getAdminCertificateMovements(accessToken ?? "", investorId!, { fundId, page, pageSize }),
  });
}

export function useFundCertificateCapTable(fundId: string = "default-fund", page: number = 1, pageSize: number = 200) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["admin", "funds", "certificates", "cap-table", fundId, page, pageSize],
    enabled: Boolean(accessToken && fundId.trim().length > 0),
    queryFn: () => getFundCertificateCapTable(accessToken ?? "", { fundId: fundId.trim(), page, pageSize }),
  });
}

export function useCertificateLedgerReconciliation(fundId?: string) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["admin", "funds", "certificates", "ledger-reconciliation", fundId ?? "ALL"],
    enabled: Boolean(accessToken),
    queryFn: () => getCertificateLedgerReconciliation(accessToken ?? "", fundId),
  });
}
