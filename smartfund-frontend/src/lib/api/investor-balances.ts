import { apiRequest } from "@/lib/api/http";
import type {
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
