import { apiRequest } from "./http";
import {
  ManualDepositReviewRequest,
  MyDepositsQuery,
  PaymentInitializationResponse,
  PaymentRequestDto,
  PaymentStatus,
  PaymentTransaction,
  RecordOfflineDepositRequest,
} from "./payment-types";

/**
 * Initiates a deposit transaction.
 */
export async function initiateDeposit(
  data: PaymentRequestDto,
  accessToken: string
): Promise<PaymentInitializationResponse> {
  return apiRequest<PaymentInitializationResponse>("/api/payments/v1/deposit", {
    method: "POST",
    body: JSON.stringify(data),
    accessToken,
  });
}

/**
 * Retrieves the status of a payment transaction.
 */
export async function getTransactionStatus(
  transactionId: string,
  accessToken: string
): Promise<PaymentTransaction> {
  return apiRequest<PaymentTransaction>(`/api/payments/v1/${transactionId}`, {
    method: "GET",
    accessToken,
  });
}

/** Polls PayOS and completes the deposit when checkout return fires before webhook. */
export async function syncDeposit(
  transactionId: string,
  accessToken: string
): Promise<PaymentTransaction> {
  return apiRequest<PaymentTransaction>(`/api/payments/v1/${transactionId}/sync`, {
    method: "POST",
    accessToken,
  });
}

export async function getPendingManualDeposits(
  accessToken: string,
  limit: number = 50
): Promise<PaymentTransaction[]> {
  return apiRequest<PaymentTransaction[]>(`/api/payments/v1/admin/manual-deposits/pending?limit=${limit}`, {
    method: "GET",
    accessToken,
  });
}

export async function confirmManualDeposit(
  transactionId: string,
  payload: ManualDepositReviewRequest,
  accessToken: string
): Promise<PaymentTransaction> {
  return apiRequest<PaymentTransaction>(`/api/payments/v1/admin/manual-deposits/${transactionId}/confirm`, {
    method: "POST",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export async function rejectManualDeposit(
  transactionId: string,
  payload: ManualDepositReviewRequest,
  accessToken: string
): Promise<PaymentTransaction> {
  return apiRequest<PaymentTransaction>(`/api/payments/v1/admin/manual-deposits/${transactionId}/reject`, {
    method: "POST",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export type AdminDepositsQuery = {
  status?: PaymentStatus;
  depositFlow?: string;
  fromUtc?: string;
  toUtc?: string;
  page?: number;
  pageSize?: number;
};

export async function recordOfflineDeposit(
  payload: RecordOfflineDepositRequest,
  accessToken: string,
): Promise<PaymentTransaction> {
  return apiRequest<PaymentTransaction>("/api/payments/v1/admin/deposits/offline", {
    method: "POST",
    body: JSON.stringify(payload),
    accessToken,
  });
}

export async function getAdminDepositHistory(
  accessToken: string,
  query: AdminDepositsQuery = {}
): Promise<PaymentTransaction[]> {
  const params = new URLSearchParams();
  if (query.status) params.set("status", query.status as PaymentStatus);
  if (query.depositFlow) params.set("depositFlow", query.depositFlow);
  if (query.fromUtc) params.set("fromUtc", query.fromUtc);
  if (query.toUtc) params.set("toUtc", query.toUtc);
  if (query.page) params.set("page", String(query.page));
  if (query.pageSize) params.set("pageSize", String(query.pageSize));

  const suffix = params.toString();
  const url = suffix
    ? `/api/payments/v1/admin/manual-deposits/history?${suffix}`
    : "/api/payments/v1/admin/manual-deposits/history";

  return apiRequest<PaymentTransaction[]>(url, {
    method: "GET",
    accessToken,
  });
}

export async function getMyDeposits(
  accessToken: string,
  query: MyDepositsQuery = {}
): Promise<PaymentTransaction[]> {
  const params = new URLSearchParams();
  if (query.status) params.set("status", query.status as PaymentStatus);
  if (query.fromUtc) params.set("fromUtc", query.fromUtc);
  if (query.toUtc) params.set("toUtc", query.toUtc);
  if (query.page) params.set("page", String(query.page));
  if (query.pageSize) params.set("pageSize", String(query.pageSize));

  const suffix = params.toString();
  const url = suffix ? `/api/payments/v1/my/deposits?${suffix}` : "/api/payments/v1/my/deposits";

  return apiRequest<PaymentTransaction[]>(url, {
    method: "GET",
    accessToken,
  });
}
