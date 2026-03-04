import { apiRequest } from "@/lib/api/http";
import type { AuditEntry, AuditStreamFilters } from "@/lib/api/admin/types";

export async function getAuditStream(
  accessToken: string,
  filters: AuditStreamFilters = {},
): Promise<AuditEntry[]> {
  const search = new URLSearchParams();
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.userId) search.set("userId", filters.userId);
  if (filters.action) search.set("action", filters.action);
  if (filters.entityType) search.set("entityType", filters.entityType);
  if (filters.entityId) search.set("entityId", filters.entityId);
  const query = search.toString();

  const path = `/api/admin/audit/stream${query ? `?${query}` : ""}`;
  return apiRequest<AuditEntry[]>(path, { accessToken });
}

