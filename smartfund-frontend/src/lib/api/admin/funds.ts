import { apiRequest } from "@/lib/api/http";
import type { FundSummary, NetFlowsOverview } from "@/lib/api/admin/types";

export async function getFundsSummary(accessToken: string): Promise<FundSummary[]> {
  return apiRequest<FundSummary[]>("/api/admin/funds/summary", { accessToken });
}

export async function getNetFlowsOverview(accessToken: string): Promise<NetFlowsOverview> {
  return apiRequest<NetFlowsOverview>("/api/admin/funds/net-flows-overview", { accessToken });
}

