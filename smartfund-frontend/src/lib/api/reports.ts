import { getClientEnv } from "@/lib/env/client";
import { apiRequest } from "@/lib/api/http";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import type {
  ManagedReportDetail,
  ManagedReportsListResponse,
} from "@/lib/api/managed-reports-types";

export async function getInvestorReports(
  accessToken: string,
  filters?: { reportType?: string },
  page = 1,
  pageSize = 20,
): Promise<ManagedReportsListResponse> {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });
  if (filters?.reportType?.trim()) {
    params.set("reportType", filters.reportType.trim());
  }

  return apiRequest<ManagedReportsListResponse>(`/api/fund-balance/v1/reports?${params}`, {
    accessToken,
  });
}

export async function getInvestorReportDetail(
  accessToken: string,
  reportId: string,
): Promise<ManagedReportDetail> {
  return apiRequest<ManagedReportDetail>(`/api/fund-balance/v1/reports/${reportId}`, {
    accessToken,
  });
}

export async function previewInvestorReportAttachment(
  accessToken: string,
  reportId: string,
  attachmentId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/fund-balance/v1/reports/${reportId}/attachments/${attachmentId}/view`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Preview investor report attachment failed: ${response.status}`);
  }

  return response.blob();
}

export async function downloadInvestorReportAttachment(
  accessToken: string,
  reportId: string,
  attachmentId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/fund-balance/v1/reports/${reportId}/attachments/${attachmentId}/download`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Download investor report attachment failed: ${response.status}`);
  }

  return response.blob();
}

export async function downloadInvestorReportBundle(
  accessToken: string,
  reportId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/fund-balance/v1/reports/${reportId}/download`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Download investor report package failed: ${response.status}`);
  }

  return response.blob();
}
