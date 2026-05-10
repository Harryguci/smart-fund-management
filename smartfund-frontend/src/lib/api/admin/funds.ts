import { apiRequest } from "@/lib/api/http";
import type {
  CreateFundRequest,
  FundDetails,
  FundSummary,
  NetFlowsOverview,
  UpdateFundRequest,
  DashboardChartDataPoint,
} from "@/lib/api/admin/types";

export async function getFundsSummary(
  accessToken: string,
): Promise<FundSummary[]> {
  return apiRequest<FundSummary[]>("/api/admin/funds/summary", { accessToken });
}

export async function getNetFlowsOverview(
  accessToken: string,
): Promise<NetFlowsOverview> {
  return apiRequest<NetFlowsOverview>("/api/admin/funds/net-flows-overview", {
    accessToken,
  });
}

export async function getFundById(
  fundId: string,
  accessToken: string,
): Promise<FundDetails> {
  return apiRequest<FundDetails>(
    `/api/admin/funds/${encodeURIComponent(fundId)}`,
    { accessToken },
  );
}

export async function createFund(
  payload: CreateFundRequest,
  accessToken: string,
): Promise<FundDetails> {
  return apiRequest<FundDetails>("/api/admin/funds", {
    method: "POST",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export async function updateFund(
  fundId: string,
  payload: UpdateFundRequest,
  accessToken: string,
): Promise<FundDetails> {
  return apiRequest<FundDetails>(
    `/api/admin/funds/${encodeURIComponent(fundId)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
      accessToken,
    },
  );
}

export async function deleteFund(
  fundId: string,
  accessToken: string,
): Promise<FundDetails> {
  return apiRequest<FundDetails>(
    `/api/admin/funds/${encodeURIComponent(fundId)}`,
    {
      method: "DELETE",
      accessToken,
    },
  );
}

export async function getAdminDashboardChart(
  months: number,
  accessToken: string,
): Promise<DashboardChartDataPoint[]> {
  return apiRequest<DashboardChartDataPoint[]>(
    `/api/admin/funds/dashboard/chart?months=${months}`,
    { accessToken },
  );
}

export async function exportNavReport(
  fundId: string,
  format: "pdf" | "xlsx" | "csv",
  accessToken: string,
  fromDate?: string,
  toDate?: string,
): Promise<Blob> {
  const params = new URLSearchParams();
  params.set("format", format);
  if (fromDate) params.set("fromDate", fromDate);
  if (toDate) params.set("toDate", toDate);

  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const url = `${baseUrl}/api/admin/funds/${encodeURIComponent(fundId)}/nav/export?${params.toString()}`;
  const response = await fetch(url, {
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  if (!response.ok) {
    throw new Error(
      `NAV export failed: ${response.status} ${response.statusText}`,
    );
  }

  return response.blob();
}

export async function exportInvestorStatement(
  format: "pdf",
  accessToken: string,
): Promise<Blob> {
  const params = new URLSearchParams();
  params.set("format", format);

  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const url = `${baseUrl}/api/investor/statement/export?${params.toString()}`;
  const response = await fetch(url, {
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  if (!response.ok) {
    throw new Error(
      `Statement export failed: ${response.status} ${response.statusText}`,
    );
  }

  return response.blob();
}

export async function exportPortfolioReport(
  portfolioId: string,
  format: "pdf" | "xlsx" | "csv",
  accessToken: string,
): Promise<Blob> {
  const params = new URLSearchParams();
  params.set("format", format);

  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const url = `${baseUrl}/api/admin/trading/portfolios/${encodeURIComponent(portfolioId)}/report/export?${params.toString()}`;
  const response = await fetch(url, {
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  if (!response.ok) {
    throw new Error(
      `Portfolio export failed: ${response.status} ${response.statusText}`,
    );
  }

  return response.blob();
}
