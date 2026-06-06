import { apiRequest } from "@/lib/api/http";
import { getApiBaseUrl } from "@/lib/api/base-url";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import { ApiError } from "@/lib/api/errors";
import type {
  CertificateMovementType,
  InvestorCertificateIssueRedeemRequest,
  InvestorCertificateMovement,
  InvestorCertificatePosition,
  InvestorCertificateRequestRecord,
  InvestorCertificateRequestSubmit,
  InvestorFundSummary,
  NavReportArtifactFormat,
  NavReportDetail,
  NavReportPreviewResponse,
  NavReportsListResponse,
  InvestorWalletSummary,
  InvestorWalletTransactionsFilters,
  InvestorWalletTransactionsResponse,
} from "@/lib/api/investor-balances-types";

function normalizeMovementType(value: unknown): CertificateMovementType {
  if (value === 1 || value === "1" || value === "Issuance" || value === "issuance") return "Issuance";
  if (value === 2 || value === "2" || value === "Redemption" || value === "redemption") return "Redemption";
  return "Issuance";
}

function normalizeMovement(item: InvestorCertificateMovement): InvestorCertificateMovement {
  return {
    ...item,
    type: normalizeMovementType((item as unknown as { type: unknown }).type),
  };
}

function normalizePosition(item: InvestorCertificatePosition): InvestorCertificatePosition {
  return {
    ...item,
    totalFundUnitsOutstanding: item.totalFundUnitsOutstanding ?? 0,
    ownershipPercentage: item.ownershipPercentage ?? 0,
  };
}

function normalizeRequestStatus(value: unknown): InvestorCertificateRequestRecord["status"] {
  if (value === 1 || value === "1" || value === "Submitted" || value === "submitted") return "Submitted";
  if (value === 2 || value === "2" || value === "Approved" || value === "approved") return "Approved";
  if (value === 3 || value === "3" || value === "Rejected" || value === "rejected") return "Rejected";
  if (value === 4 || value === "4" || value === "Executed" || value === "executed") return "Executed";
  return "Submitted";
}

function normalizeCertificateRequest(item: InvestorCertificateRequestRecord): InvestorCertificateRequestRecord {
  return {
    ...item,
    type: normalizeMovementType((item as unknown as { type: unknown }).type),
    status: normalizeRequestStatus((item as unknown as { status: unknown }).status),
  };
}

export async function getInvestorWalletSummary(accessToken: string): Promise<InvestorWalletSummary> {
  return apiRequest<InvestorWalletSummary>("/api/fund-balance/v1/balances/summary", {
    method: "GET",
    accessToken,
  });
}

export async function getInvestorFundSummaries(accessToken: string): Promise<InvestorFundSummary[]> {
  return apiRequest<InvestorFundSummary[]>("/api/fund-balance/v1/summary", {
    method: "GET",
    accessToken,
  });
}

export async function getInvestorWalletTransactions(
  accessToken: string,
  filters: InvestorWalletTransactionsFilters = {}
): Promise<InvestorWalletTransactionsResponse> {
  const search = new URLSearchParams();
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.currency) search.set("currency", filters.currency);
  if (filters.page) search.set("page", String(filters.page));
  if (filters.pageSize) search.set("pageSize", String(filters.pageSize));
  const query = search.toString();

  return apiRequest<InvestorWalletTransactionsResponse>(
    `/api/fund-balance/v1/balances/transactions${query ? `?${query}` : ""}`,
    {
      method: "GET",
      accessToken,
    }
  );
}

export async function getInvestorCertificatePosition(
  accessToken: string,
  fundId: string = "default-fund"
): Promise<InvestorCertificatePosition> {
  const query = new URLSearchParams({ fundId }).toString();
  const response = await apiRequest<InvestorCertificatePosition>(`/api/fund-balance/v1/certificates/positions/me?${query}`, {
    method: "GET",
    accessToken,
  });
  return normalizePosition(response);
}

export async function getInvestorCertificatePositionsAllFunds(accessToken: string): Promise<InvestorCertificatePosition[]> {
  try {
    const response = await apiRequest<InvestorCertificatePosition[]>(
      "/api/fund-balance/v1/certificates/positions/me/all",
      {
        method: "GET",
        accessToken,
      }
    );
    return response.map(normalizePosition);
  } catch (error) {
    // Some environments may not expose the /all route yet.
    if (error instanceof ApiError && error.status === 404) {
      const position = await getInvestorCertificatePosition(accessToken, "default-fund");
      return [position];
    }
    throw error;
  }
}

export async function getInvestorCertificateMovements(
  accessToken: string,
  options: { fundId?: string; page?: number; pageSize?: number } = {}
): Promise<InvestorCertificateMovement[]> {
  const search = new URLSearchParams();
  if (options.fundId) search.set("fundId", options.fundId);
  if (options.page) search.set("page", String(options.page));
  if (options.pageSize) search.set("pageSize", String(options.pageSize));
  const query = search.toString();
  const response = await apiRequest<InvestorCertificateMovement[]>(`/api/fund-balance/v1/certificates/movements/me?${query}`, {
    method: "GET",
    accessToken,
  });
  return response.map(normalizeMovement);
}

export async function submitInvestorCertificateRequest(
  accessToken: string,
  payload: InvestorCertificateRequestSubmit
): Promise<InvestorCertificateRequestRecord> {
  const { type, ...rest } = payload;
  const response = await apiRequest<InvestorCertificateRequestRecord>("/api/fund-balance/v1/certificates/requests", {
    method: "POST",
    accessToken,
    body: JSON.stringify({
      ...rest,
      type: type === "Redemption" ? 2 : 1,
    }),
  });
  return normalizeCertificateRequest(response);
}

export async function createInvestorCertificateIssuance(
  accessToken: string,
  payload: InvestorCertificateIssueRedeemRequest
): Promise<InvestorCertificateMovement> {
  const response = await apiRequest<InvestorCertificateMovement>("/api/fund-balance/v1/certificates/issuance", {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
  return normalizeMovement(response);
}

export async function createInvestorCertificateRedemption(
  accessToken: string,
  payload: InvestorCertificateIssueRedeemRequest
): Promise<InvestorCertificateMovement> {
  const response = await apiRequest<InvestorCertificateMovement>("/api/fund-balance/v1/certificates/redemption", {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
  return normalizeMovement(response);
}

export async function getInvestorNavReports(
  accessToken: string,
  fundId?: string,
  page = 1,
  pageSize = 20,
): Promise<NavReportsListResponse> {
  const search = new URLSearchParams();
  if (fundId) search.set("fundId", fundId);
  search.set("page", String(page));
  search.set("pageSize", String(pageSize));

  return apiRequest<NavReportsListResponse>(
    `/api/fund-balance/v1/nav/reports?${search.toString()}`,
    {
      method: "GET",
      accessToken,
    },
  );
}

export async function getInvestorNavReportDetail(
  accessToken: string,
  reportId: string,
): Promise<NavReportDetail> {
  return apiRequest<NavReportDetail>(
    `/api/fund-balance/v1/nav/reports/${reportId}`,
    {
      method: "GET",
      accessToken,
    },
  );
}

export async function viewInvestorNavReport(
  accessToken: string,
  reportId: string,
  format: NavReportArtifactFormat,
): Promise<NavReportPreviewResponse> {
  const baseUrl = getApiBaseUrl();
  const res = await fetch(
    `${baseUrl}/api/fund-balance/v1/nav/reports/${reportId}/view?format=${encodeURIComponent(format)}`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        "Content-Type": "application/octet-stream",
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );
  if (!res.ok) {
    throw new Error(`Preview investor NAV report failed: ${res.status}`);
  }

  if (format === "xlsx") {
    return { kind: "spreadsheet", preview: await res.json() };
  }

  return { kind: "blob", blob: await res.blob() };
}

export async function downloadInvestorNavReport(
  accessToken: string,
  reportId: string,
  format: NavReportArtifactFormat,
): Promise<Blob> {
  const baseUrl = getApiBaseUrl();
  const res = await fetch(
    `${baseUrl}/api/fund-balance/v1/nav/reports/${reportId}/download?format=${encodeURIComponent(format)}`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        "Content-Type": "application/octet-stream",
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );
  if (!res.ok) {
    throw new Error(`Download investor NAV report failed: ${res.status}`);
  }

  return res.blob();
}
