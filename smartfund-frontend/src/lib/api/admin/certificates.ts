import { apiRequest } from "@/lib/api/http";

export type AdminCertificateMovementType = "Issuance" | "Redemption";
export type AdminCertificateRequestStatus = "Submitted" | "Approved" | "Rejected" | "Executed" | "Unknown";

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
  referenceId?: string | null;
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
  referenceId?: string;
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
  totalFundUnitsOutstanding: number;
  ownershipPercentage: number;
  updatedAtUtc: string;
};

export type FundCapTableEntry = {
  investorId: string;
  unitsBalance: number;
  totalFundUnitsOutstanding: number;
  ownershipPercentage: number;
  updatedAtUtc: string;
};

export type FundCapTableResponse = {
  fundId: string;
  page: number;
  pageSize: number;
  total: number;
  items: FundCapTableEntry[];
};

export type CertificateLedgerReconciliationRow = {
  fundId: string;
  positionsSumUnits: number;
  movementsNetUnits: number;
  isConsistent: boolean;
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
  if (value === 1 || value === "1" || value === "Issuance" || value === "issuance") return "Issuance";
  if (value === 2 || value === "2" || value === "Redemption" || value === "redemption") return "Redemption";
  return "Issuance";
}

function normalizeRequestStatus(value: unknown): AdminCertificateRequestStatus {
  if (value === 1 || value === "1" || value === "Submitted") return "Submitted";
  if (value === 2 || value === "2" || value === "Approved") return "Approved";
  if (value === 3 || value === "3" || value === "Rejected") return "Rejected";
  if (value === 4 || value === "4" || value === "Executed") return "Executed";
  if (typeof value === "string") {
    const v = value.trim().toLowerCase();
    if (v === "submitted") return "Submitted";
    if (v === "approved") return "Approved";
    if (v === "rejected") return "Rejected";
    if (v === "executed") return "Executed";
  }
  // Do not default to Submitted — mislabels rows when the API sends an unmapped value and breaks approve UX.
  return "Unknown";
}

function normalizeRequest(item: AdminCertificateRequest): AdminCertificateRequest {
  return {
    ...item,
    type: normalizeMovementType((item as unknown as { type: unknown }).type),
    status: normalizeRequestStatus((item as unknown as { status: unknown }).status),
  };
}

function normalizeAdminPosition(item: AdminCertificatePosition): AdminCertificatePosition {
  return {
    ...item,
    totalFundUnitsOutstanding: item.totalFundUnitsOutstanding ?? 0,
    ownershipPercentage: item.ownershipPercentage ?? 0,
  };
}

function normalizeReconciliationRow(item: CertificateLedgerReconciliationRow): CertificateLedgerReconciliationRow {
  return {
    ...item,
    isConsistent:
      typeof item.isConsistent === "boolean"
        ? item.isConsistent
        : (item as unknown as { isConsistent?: boolean }).isConsistent ?? false,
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

export async function executeCertificateRequest(
  accessToken: string,
  requestId: string,
  payload: AdminCertificateDecisionPayload
): Promise<AdminCertificateRequest> {
  const response = await apiRequest<AdminCertificateRequest>(`/api/admin/funds/certificates/requests/${requestId}/execute`, {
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
  const response = await apiRequest<AdminCertificatePosition>(`/api/admin/funds/certificates/positions?${query}`, {
    accessToken,
  });
  return normalizeAdminPosition(response);
}

export async function getFundCertificateCapTable(
  accessToken: string,
  options: { fundId?: string; page?: number; pageSize?: number } = {}
): Promise<FundCapTableResponse> {
  const search = new URLSearchParams();
  search.set("fundId", options.fundId ?? "default-fund");
  if (options.page) search.set("page", String(options.page));
  if (options.pageSize) search.set("pageSize", String(options.pageSize));
  return apiRequest<FundCapTableResponse>(`/api/admin/funds/certificates/cap-table?${search.toString()}`, {
    accessToken,
  });
}

export async function getCertificateLedgerReconciliation(
  accessToken: string,
  fundId?: string
): Promise<CertificateLedgerReconciliationRow[]> {
  const search = new URLSearchParams();
  if (fundId) search.set("fundId", fundId);
  const query = search.toString();
  const response = await apiRequest<CertificateLedgerReconciliationRow[]>(
    `/api/admin/funds/certificates/ledger-reconciliation${query ? `?${query}` : ""}`,
    { accessToken }
  );
  return response.map(normalizeReconciliationRow);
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
