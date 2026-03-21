export type InvestorWalletBalanceItem = {
  currency: string;
  balance: number;
  updatedAtUtc: string;
};

export type InvestorWalletSummary = {
  investorId: string;
  totalBalance: number;
  totalCredited: number;
  lastTransactionAtUtc?: string | null;
  balances: InvestorWalletBalanceItem[];
};

export type InvestorWalletTransactionsFilters = {
  fromDate?: string;
  toDate?: string;
  currency?: string;
  page?: number;
  pageSize?: number;
};

export type InvestorWalletTransaction = {
  transactionId: string;
  investorId: string;
  amount: number;
  currency: string;
  provider: string;
  method: string;
  occurredAtUtc: string;
  creditedAtUtc: string;
};

export type InvestorWalletTransactionsResponse = {
  page: number;
  pageSize: number;
  total: number;
  items: InvestorWalletTransaction[];
};
