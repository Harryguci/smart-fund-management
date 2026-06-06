import { apiRequest } from "@/lib/api/http";
import { getApiBaseUrl } from "@/lib/api/base-url";
import type {
  InvestorWalletAdjustmentRequest,
  InvestorWalletAdjustmentResponse,
  InvestorWalletSummary,
  InvestorWalletTransactionsFilters,
  InvestorWalletTransactionsResponse,
} from "@/lib/api/investor-balances-types";

export async function getAdminInvestorWalletSummary(
  accessToken: string,
  investorId: string,
): Promise<InvestorWalletSummary> {
  const query = new URLSearchParams({ investorId }).toString();
  return apiRequest<InvestorWalletSummary>(`/api/admin/funds/wallets/summary?${query}`, {
    accessToken,
  });
}

export async function getAdminInvestorWalletTransactions(
  accessToken: string,
  investorId: string,
  filters: InvestorWalletTransactionsFilters = {},
): Promise<InvestorWalletTransactionsResponse> {
  const search = new URLSearchParams({ investorId });
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.currency) search.set("currency", filters.currency);
  if (filters.page) search.set("page", String(filters.page));
  if (filters.pageSize) search.set("pageSize", String(filters.pageSize));

  return apiRequest<InvestorWalletTransactionsResponse>(
    `/api/admin/funds/wallets/transactions?${search.toString()}`,
    {
      accessToken,
    },
  );
}

export async function exportAdminInvestorWalletTransactions(
  accessToken: string,
  investorId: string,
  filters: InvestorWalletTransactionsFilters = {},
): Promise<Blob> {
  const search = new URLSearchParams({ investorId });
  if (filters.fromDate) search.set("fromDate", filters.fromDate);
  if (filters.toDate) search.set("toDate", filters.toDate);
  if (filters.currency) search.set("currency", filters.currency);

  const baseUrl = getApiBaseUrl();
  const url = `${baseUrl}/api/admin/funds/wallets/transactions/export?${search.toString()}`;
  const response = await fetch(url, {
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  if (!response.ok) {
    throw new Error(`Wallet CSV export failed: ${response.status} ${response.statusText}`);
  }

  return response.blob();
}

export async function adjustAdminInvestorWallet(
  accessToken: string,
  investorId: string,
  request: InvestorWalletAdjustmentRequest,
): Promise<InvestorWalletAdjustmentResponse> {
  const baseUrl = getApiBaseUrl();
  const response = await fetch(
    `${baseUrl}/api/admin/funds/wallets/adjustments?investorId=${encodeURIComponent(investorId)}`,
    {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${accessToken}`,
      },
      body: JSON.stringify(request),
    },
  );

  if (!response.ok) {
    throw new Error(`Wallet adjustment failed: ${response.status} ${response.statusText}`);
  }

  return response.json() as Promise<InvestorWalletAdjustmentResponse>;
}
