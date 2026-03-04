"use client";

import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  getComplianceBreaches,
  postComplianceAction,
} from "@/lib/api/admin/compliance";
import type {
  ComplianceActionRequest,
  ComplianceBreach,
  ComplianceBreachFilters,
} from "@/lib/api/admin/types";

export function useComplianceBreaches(filters: ComplianceBreachFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<ComplianceBreach[]>({
    queryKey: ["admin", "compliance", "breaches", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getComplianceBreaches(accessToken ?? "", filters),
  });
}

export function useComplianceAction() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({
      breachId,
      payload,
    }: {
      breachId: string;
      payload: ComplianceActionRequest;
    }) => {
      await postComplianceAction(accessToken ?? "", breachId, payload);
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["admin", "compliance", "breaches"] });
    },
  });
}

