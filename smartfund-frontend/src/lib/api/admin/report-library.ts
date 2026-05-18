import { getClientEnv } from "@/lib/env/client";
import { apiRequest } from "@/lib/api/http";
import { buildApiFetchHeaders } from "@/lib/api/fetch-headers";
import type {
  ManagedReportDetail,
  ManagedReportsListResponse,
} from "@/lib/api/managed-reports-types";

export async function createManagedReport(
  accessToken: string,
  payload: { reportType: string; title: string; summary?: string; files: File[] },
): Promise<ManagedReportDetail> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const formData = new FormData();
  formData.append("reportType", payload.reportType);
  formData.append("title", payload.title);
  if (payload.summary?.trim()) {
    formData.append("summary", payload.summary.trim());
  }
  for (const file of payload.files) {
    formData.append("files", file);
  }

  const response = await fetch(`${baseUrl}/api/admin/funds/report-library`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
    body: formData,
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || `Report upload failed: ${response.status}`);
  }

  return response.json();
}

export async function getManagedReportsList(
  accessToken: string,
  filters?: { reportType?: string; status?: string },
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
  if (filters?.status?.trim()) {
    params.set("status", filters.status.trim());
  }

  return apiRequest<ManagedReportsListResponse>(`/api/admin/funds/report-library?${params}`, {
    accessToken,
  });
}

export async function getManagedReportDetail(
  accessToken: string,
  reportId: string,
): Promise<ManagedReportDetail> {
  return apiRequest<ManagedReportDetail>(`/api/admin/funds/report-library/${reportId}`, {
    accessToken,
  });
}

export async function previewManagedReportAttachment(
  accessToken: string,
  reportId: string,
  attachmentId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/admin/funds/report-library/${reportId}/attachments/${attachmentId}/view`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Preview report attachment failed: ${response.status}`);
  }

  return response.blob();
}

export async function downloadManagedReportAttachment(
  accessToken: string,
  reportId: string,
  attachmentId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/admin/funds/report-library/${reportId}/attachments/${attachmentId}/download`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Download report attachment failed: ${response.status}`);
  }

  return response.blob();
}

export async function publishManagedReport(
  accessToken: string,
  reportId: string,
): Promise<ManagedReportDetail> {
  return apiRequest<ManagedReportDetail>(`/api/admin/funds/report-library/${reportId}/publish`, {
    accessToken,
    method: "POST",
  });
}

export async function downloadManagedReportBundle(
  accessToken: string,
  reportId: string,
): Promise<Blob> {
  const baseUrl = getClientEnv().NEXT_PUBLIC_API_URL;
  const response = await fetch(
    `${baseUrl}/api/admin/funds/report-library/${reportId}/download`,
    {
      headers: buildApiFetchHeaders(baseUrl, {
        Authorization: `Bearer ${accessToken}`,
      }),
    },
  );

  if (!response.ok) {
    throw new Error(`Download report package failed: ${response.status}`);
  }

  return response.blob();
}
