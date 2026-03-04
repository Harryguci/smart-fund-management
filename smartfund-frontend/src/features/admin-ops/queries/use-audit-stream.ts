"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getAuditStream } from "@/lib/api/admin/audit";
import type { AuditEntry, AuditStreamFilters } from "@/lib/api/admin/types";

export function useAuditStream(filters: AuditStreamFilters) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery<AuditEntry[]>({
    queryKey: ["admin", "audit", "stream", filters],
    enabled: Boolean(accessToken),
    queryFn: () => getAuditStream(accessToken ?? "", filters),
  });
}

