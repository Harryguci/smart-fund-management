"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getFundsSummary, getNetFlowsOverview } from "@/lib/api/admin/funds";
import type { FundSummary, NetFlowsOverview } from "@/lib/api/admin/types";

export function useFundsSummary() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<FundSummary[]>({
    queryKey: ["admin", "funds", "summary"],
    enabled: Boolean(accessToken),
    queryFn: () => getFundsSummary(accessToken ?? ""),
  });
}

export function useNetFlowsOverview() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<NetFlowsOverview>({
    queryKey: ["admin", "funds", "net-flows-overview"],
    enabled: Boolean(accessToken),
    queryFn: () => getNetFlowsOverview(accessToken ?? ""),
  });
}

