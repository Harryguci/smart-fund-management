import { apiRequest } from "@/lib/api/http";
import type { FundFlowEntry, FundFlowsFilters } from "@/lib/api/admin/types";

export async function getFundFlows(
  accessToken: string,
  filters: FundFlowsFilters = {},
): Promise<FundFlowEntry[]> {
  const search = new URLSearchParams();
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.fundId) search.set("fundId", filters.fundId);
  if (filters.transactionType) search.set("transactionType", filters.transactionType);
  if (filters.channel) search.set("channel", filters.channel);
  const query = search.toString();

  const path = `/api/admin/funds/flows${query ? `?${query}` : ""}`;
  return apiRequest<FundFlowEntry[]>(path, { accessToken });
}

