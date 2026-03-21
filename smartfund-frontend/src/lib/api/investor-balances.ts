import { apiRequest } from "@/lib/api/http";
import type {
  InvestorCertificateIssueRedeemRequest,
  InvestorCertificateMovement,
  InvestorCertificatePosition,
  InvestorWalletSummary,
  InvestorWalletTransactionsFilters,
  InvestorWalletTransactionsResponse,
} from "@/lib/api/investor-balances-types";

export async function getInvestorWalletSummary(accessToken: string): Promise<InvestorWalletSummary> {
  return apiRequest<InvestorWalletSummary>("/api/fund-balance/v1/balances/summary", {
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
  return apiRequest<InvestorCertificatePosition>(`/api/fund-balance/v1/certificates/positions/me?${query}`, {
    method: "GET",
    accessToken,
  });
}

export async function getInvestorCertificateMovements(
  accessToken: string,
  options: { fundId?: string; page?: number; pageSize?: number } = {}
): Promise<InvestorCertificateMovement[]> {
  const search = new URLSearchParams();
  search.set("fundId", options.fundId ?? "default-fund");
  if (options.page) search.set("page", String(options.page));
  if (options.pageSize) search.set("pageSize", String(options.pageSize));
  const query = search.toString();
  return apiRequest<InvestorCertificateMovement[]>(`/api/fund-balance/v1/certificates/movements/me?${query}`, {
    method: "GET",
    accessToken,
  });
}

export async function createInvestorCertificateIssuance(
  accessToken: string,
  payload: InvestorCertificateIssueRedeemRequest
): Promise<InvestorCertificateMovement> {
  return apiRequest<InvestorCertificateMovement>("/api/fund-balance/v1/certificates/issuance", {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
}

export async function createInvestorCertificateRedemption(
  accessToken: string,
  payload: InvestorCertificateIssueRedeemRequest
): Promise<InvestorCertificateMovement> {
  return apiRequest<InvestorCertificateMovement>("/api/fund-balance/v1/certificates/redemption", {
    method: "POST",
    accessToken,
    body: JSON.stringify(payload),
  });
}
