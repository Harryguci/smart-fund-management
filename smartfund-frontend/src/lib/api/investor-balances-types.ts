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

export type CertificateMovementType = "Issuance" | "Redemption";

export type InvestorCertificatePosition = {
  investorId: string;
  fundId: string;
  unitsBalance: number;
  updatedAtUtc: string;
};

export type InvestorCertificateMovement = {
  movementId: string;
  investorId: string;
  fundId: string;
  type: CertificateMovementType;
  units: number;
  amount: number;
  currency: string;
  referenceId?: string | null;
  idempotencyKey: string;
  occurredAtUtc: string;
};

export type InvestorCertificateIssueRedeemRequest = {
  units: number;
  amount: number;
  currency?: string;
  referenceId?: string;
  idempotencyKey?: string;
  fundId?: string;
};
