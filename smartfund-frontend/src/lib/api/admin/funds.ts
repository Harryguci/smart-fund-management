import { apiRequest } from "@/lib/api/http";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import type {
  CreateFundRequest,
  FundDetails,
  FundSummary,
  NetFlowsOverview,
  NavReportArtifactFormat,
  NavReportDetail,
  NavReportPreviewResponse,
  NavReportsListResponse,
  UpdateFundRequest,
  DashboardChartDataPoint,
} from "@/lib/api/admin/types";
import type { ExportFormat } from "@/lib/export-utils";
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
  format: ExportFormat,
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
    headers: buildApiFetchHeaders(baseUrl, {
      "Content-Type": "application/octet-stream",
      Authorization: `Bearer ${accessToken}`,
    }),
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
    headers: buildApiFetchHeaders(baseUrl, {
      "Content-Type": "application/octet-stream",
      Authorization: `Bearer ${accessToken}`,
    }),
  });

  if (!response.ok) {
    throw new Error(
      `Statement export failed: ${response.status} ${response.statusText}`,
    );
  }

  return response.blob();
}

export async function createNavReport(
  fundId: string,
  accessToken: string,
  fromDate?: string,
  toDate?: string,
): Promise<NavReportDetail> {
  return apiRequest<NavReportDetail>("/api/admin/funds/reports", {
    method: "POST",
    accessToken,
    body: JSON.stringify({
      fundId,
      fromDate: fromDate || null,
      toDate: toDate || null,
    }),
  });
}

export async function getNavReportsList(
  accessToken: string,
  fundId?: string,
  status?: string,
  page = 1,
  pageSize = 20,
): Promise<NavReportsListResponse> {
  const params = new URLSearchParams();
  if (fundId) params.set("fundId", fundId);
  if (status) params.set("status", status);
  params.set("page", String(page));
  params.set("pageSize", String(pageSize));
  return apiRequest<NavReportsListResponse>(`/api/admin/funds/reports?${params}`, {
    method: "GET",
    accessToken,
  });
}

export async function publishNavReport(
  reportId: string,
  accessToken: string,
): Promise<NavReportDetail> {
  return apiRequest<NavReportDetail>(`/api/admin/funds/reports/${reportId}/publish`, {
    method: "PUT",
    accessToken,
  });
}

export async function getNavReportDetail(
  reportId: string,
  accessToken: string,
): Promise<NavReportDetail> {
  return apiRequest<NavReportDetail>(`/api/admin/funds/reports/${reportId}`, {
    method: "GET",
    accessToken,
  });
}

export async function viewNavReport(
  reportId: string,
  format: NavReportArtifactFormat,
  accessToken: string,
): Promise<NavReportPreviewResponse> {
  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const res = await fetch(
    `${baseUrl}/api/admin/funds/reports/${reportId}/view?format=${encodeURIComponent(format)}`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        "Content-Type": "application/octet-stream",
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );
  if (!res.ok) {
    throw new Error(`Preview NAV report failed: ${res.status}`);
  }

  if (format === "xlsx") {
    return { kind: "spreadsheet", preview: await res.json() };
  }

  return { kind: "blob", blob: await res.blob() };
}

export async function downloadNavReport(
  reportId: string,
  format: NavReportArtifactFormat,
  accessToken: string,
): Promise<Blob> {
  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const res = await fetch(
    `${baseUrl}/api/admin/funds/reports/${reportId}/download?format=${encodeURIComponent(format)}`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        "Content-Type": "application/octet-stream",
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );
  if (!res.ok) throw new Error(`Download NAV report failed: ${res.status}`);
  return res.blob();
}

export async function exportPortfolioReport(
  portfolioId: string,
  format: ExportFormat,
  accessToken: string,
  fromDate?: string,
  toDate?: string,
): Promise<Blob> {
  const params = new URLSearchParams();
  params.set("format", format);
  if (fromDate) params.set("fromDate", fromDate);
  if (toDate) params.set("toDate", toDate);

  const baseUrl = process.env.NEXT_PUBLIC_API_URL ?? "";
  const url = `${baseUrl}/api/admin/trading/portfolios/${encodeURIComponent(portfolioId)}/report/export?${params.toString()}`;
  const response = await fetch(url, {
    headers: buildApiFetchHeaders(baseUrl, {
      "Content-Type": "application/octet-stream",
      Authorization: `Bearer ${accessToken}`,
    }),
  });

  if (!response.ok) {
    throw new Error(
      `Portfolio export failed: ${response.status} ${response.statusText}`,
    );
  }

  return response.blob();
}
