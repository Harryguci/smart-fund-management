import { apiRequest } from "@/lib/api/http";
import type { AuditEntry, AuditStreamFilters, CreateAuditEntryRequest } from "@/lib/api/admin/types";

export async function getAuditStream(
  accessToken: string,
  filters: AuditStreamFilters = {},
): Promise<AuditEntry[]> {
  const search = new URLSearchParams();
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.actor) search.set("actor", filters.actor);
  if (filters.userId) search.set("userId", filters.userId);
  if (filters.action) search.set("action", filters.action);
  if (filters.entityType) search.set("entityType", filters.entityType);
  if (filters.entityId) search.set("entityId", filters.entityId);
  if (filters.result) search.set("result", filters.result);
  if (filters.limit != null) search.set("limit", String(filters.limit));
  if (filters.offset != null) search.set("offset", String(filters.offset));

  const query = search.toString();
  return apiRequest<AuditEntry[]>(`/api/audit/stream${query ? `?${query}` : ""}`, {
    accessToken,
  });
}

export async function createAdminAuditEntry(
  accessToken: string,
  request: CreateAuditEntryRequest,
): Promise<void> {
  await apiRequest<void>("/api/audit/log", {
    method: "POST",
    body: JSON.stringify(request),
    accessToken,
  });
}
