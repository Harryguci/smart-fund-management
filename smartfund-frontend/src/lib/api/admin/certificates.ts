import { apiRequest } from "@/lib/api/http";

export type AdminCertificateMovementType = "Issuance" | "Redemption";
export type AdminCertificateRequestStatus = "Submitted" | "Approved" | "Rejected" | "Executed";

export type AdminCertificateRequest = {
  requestId: string;
  investorId: string;
  fundId: string;
  type: AdminCertificateMovementType;
  units: number;
  amount: number;
  currency: string;
  status: AdminCertificateRequestStatus;
  submittedBy: string;
  reviewedBy?: string | null;
  executedMovementId?: string | null;
  note?: string | null;
  idempotencyKey: string;
  createdAtUtc: string;
  reviewedAtUtc?: string | null;
  executedAtUtc?: string | null;
};

export type AdminCertificateCreateRequestPayload = {
  investorId: string;
  fundId?: string;
  type: AdminCertificateMovementType;
  units: number;
  amount: number;
  currency?: string;
  note?: string;
  idempotencyKey?: string;
};

export type AdminCertificateDecisionPayload = {
  note?: string;
};

export type AdminCertificateRequestsFilters = {
  status?: AdminCertificateRequestStatus;
  investorId?: string;
  fundId?: string;
  page?: number;
  pageSize?: number;
};

export type AdminCertificatePosition = {
  investorId: string;
  fundId: string;
  unitsBalance: number;
  updatedAtUtc: string;
};

export type AdminCertificateMovement = {
  movementId: string;
  investorId: string;
  fundId: string;
  type: AdminCertificateMovementType;
  units: number;
  amount: number;
  currency: string;
  referenceId?: string | null;
  idempotencyKey: string;
  occurredAtUtc: string;
};

function normalizeMovementType(value: unknown): AdminCertificateMovementType {
  if (value === 1 || value === "1" || value === "Issuance") return "Issuance";
  if (value === 2 || value === "2" || value === "Redemption") return "Redemption";
  return "Issuance";
}

function normalizeRequestStatus(value: unknown): AdminCertificateRequestStatus {
  if (value === 1 || value === "1" || value === "Submitted") return "Submitted";
  if (value === 2 || value === "2" || value === "Approved") return "Approved";
  if (value === 3 || value === "3" || value === "Rejected") return "Rejected";
  if (value === 4 || value === "4" || value === "Executed") return "Executed";
  return "Submitted";
}

function normalizeRequest(item: AdminCertificateRequest): AdminCertificateRequest {
  return {
    ...item,
    type: normalizeMovementType((item as unknown as { type: unknown }).type),
    status: normalizeRequestStatus((item as unknown as { status: unknown }).status),
  };
}

function normalizeMovement(item: AdminCertificateMovement): AdminCertificateMovement {
  return {
    ...item,
    type: normalizeMovementType((item as unknown as { type: unknown }).type),
  };
}

export async function createCertificateRequest(
  accessToken: string,
  payload: AdminCertificateCreateRequestPayload
): Promise<AdminCertificateRequest> {
  const normalizedType = payload.type === "Issuance" ? 1 : 2;
  const response = await apiRequest<AdminCertificateRequest>("/api/admin/funds/certificates/requests", {
    method: "POST",
    accessToken,
    body: JSON.stringify({
      ...payload,
      type: normalizedType,
    }),
  });
  return normalizeRequest(response);
}

export async function getCertificateRequests(
  accessToken: string,
  filters: AdminCertificateRequestsFilters = {}
): Promise<AdminCertificateRequest[]> {
  const search = new URLSearchParams();
  if (filters.status) search.set("status", filters.status);
  if (filters.investorId) search.set("investorId", filters.investorId);
  if (filters.fundId) search.set("fundId", filters.fundId);
  if (filters.page) search.set("page", String(filters.page));
  if (filters.pageSize) search.set("pageSize", String(filters.pageSize));
  const query = search.toString();
  const response = await apiRequest<AdminCertificateRequest[]>(`/api/admin/funds/certificates/requests${query ? `?${query}` : ""}`, {
    accessToken,
  });
  return response.map(normalizeRequest);
}

export async function approveCertificateRequest(
  accessToken: string,
  requestId: string,
  payload: AdminCertificateDecisionPayload
): Promise<AdminCertificateRequest> {
  const response = await apiRequest<AdminCertificateRequest>(`/api/admin/funds/certificates/requests/${requestId}/approve`, {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
  return normalizeRequest(response);
}

export async function rejectCertificateRequest(
  accessToken: string,
  requestId: string,
  payload: AdminCertificateDecisionPayload
): Promise<AdminCertificateRequest> {
  const response = await apiRequest<AdminCertificateRequest>(`/api/admin/funds/certificates/requests/${requestId}/reject`, {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
  return normalizeRequest(response);
}

export async function getAdminCertificatePosition(
  accessToken: string,
  investorId: string,
  fundId: string = "default-fund"
): Promise<AdminCertificatePosition> {
  const query = new URLSearchParams({ investorId, fundId }).toString();
  return apiRequest<AdminCertificatePosition>(`/api/admin/funds/certificates/positions?${query}`, { accessToken });
}

export async function getAdminCertificateMovements(
  accessToken: string,
  investorId: string,
  options: { fundId?: string; page?: number; pageSize?: number } = {}
): Promise<AdminCertificateMovement[]> {
  const search = new URLSearchParams();
  search.set("investorId", investorId);
  search.set("fundId", options.fundId ?? "default-fund");
  if (options.page) search.set("page", String(options.page));
  if (options.pageSize) search.set("pageSize", String(options.pageSize));
  const response = await apiRequest<AdminCertificateMovement[]>(`/api/admin/funds/certificates/movements?${search.toString()}`, {
    accessToken,
  });
  return response.map(normalizeMovement);
}
