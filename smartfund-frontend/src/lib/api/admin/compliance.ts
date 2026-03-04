import { apiRequest } from "@/lib/api/http";
import type {
  ComplianceActionRequest,
  ComplianceBreach,
  ComplianceBreachFilters,
} from "@/lib/api/admin/types";

export async function getComplianceBreaches(
  accessToken: string,
  filters: ComplianceBreachFilters = {},
): Promise<ComplianceBreach[]> {
  const search = new URLSearchParams();
  if (filters.status) search.set("status", filters.status);
  if (filters.severity) search.set("severity", filters.severity);
  if (filters.fundId) search.set("fundId", filters.fundId);
  if (filters.ruleCode) search.set("ruleCode", filters.ruleCode);
  const query = search.toString();

  const path = `/api/admin/compliance/breaches${query ? `?${query}` : ""}`;
  return apiRequest<ComplianceBreach[]>(path, { accessToken });
}

export async function postComplianceAction(
  accessToken: string,
  breachId: string,
  payload: ComplianceActionRequest,
): Promise<void> {
  await apiRequest<void>(`/api/admin/compliance/breaches/${encodeURIComponent(breachId)}/actions`, {
    accessToken,
    method: "POST",
    body: JSON.stringify(payload),
  });
}

