import { apiRequest } from "@/lib/api/http";
import type {
  CreateFundRequest,
  FundDetails,
  FundSummary,
  NetFlowsOverview,
  UpdateFundRequest,
  DashboardChartDataPoint,
} from "@/lib/api/admin/types";

export async function getFundsSummary(accessToken: string): Promise<FundSummary[]> {
  return apiRequest<FundSummary[]>("/api/admin/funds/summary", { accessToken });
}

export async function getNetFlowsOverview(accessToken: string): Promise<NetFlowsOverview> {
  return apiRequest<NetFlowsOverview>("/api/admin/funds/net-flows-overview", { accessToken });
}

export async function getFundById(fundId: string, accessToken: string): Promise<FundDetails> {
  return apiRequest<FundDetails>(`/api/admin/funds/${encodeURIComponent(fundId)}`, { accessToken });
}

export async function createFund(payload: CreateFundRequest, accessToken: string): Promise<FundDetails> {
  return apiRequest<FundDetails>("/api/admin/funds", {
    method: "POST",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export async function updateFund(fundId: string, payload: UpdateFundRequest, accessToken: string): Promise<FundDetails> {
  return apiRequest<FundDetails>(`/api/admin/funds/${encodeURIComponent(fundId)}`, {
    method: "PUT",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export async function deleteFund(fundId: string, accessToken: string): Promise<FundDetails> {
  return apiRequest<FundDetails>(`/api/admin/funds/${encodeURIComponent(fundId)}`, {
    method: "DELETE",
    accessToken,
  });
}

export async function getAdminDashboardChart(months: number, accessToken: string): Promise<DashboardChartDataPoint[]> {
  return apiRequest<DashboardChartDataPoint[]>(`/api/admin/funds/dashboard/chart?months=${months}`, { accessToken });
}
