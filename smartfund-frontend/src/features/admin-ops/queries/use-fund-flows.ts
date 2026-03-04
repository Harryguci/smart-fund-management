"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getFundFlows } from "@/lib/api/admin/flows";
import type { FundFlowEntry, FundFlowsFilters } from "@/lib/api/admin/types";

export function useFundFlows(filters: FundFlowsFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FundFlowEntry[]>({
    queryKey: ["admin", "funds", "flows", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getFundFlows(accessToken ?? "", filters),
  });
}

