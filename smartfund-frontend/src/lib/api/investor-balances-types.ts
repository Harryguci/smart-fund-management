export type InvestorWalletBalanceItem = {
  currency: string;
  balance: number;
  updatedAtUtc: string;
};

export type InvestorFundSummary = {
  fundId: string;
  name: string;
  currency: string;
  nav: number;
  navDate: string;
  aum: number;
  aumChange1d?: number | null;
  cashPercentage?: number | null;
  investorCount?: number | null;
  status: string;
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
  note?: string | null;
  referenceId?: string | null;
  occurredAtUtc: string;
  creditedAtUtc: string;
};

export type InvestorWalletTransactionsResponse = {
  page: number;
  pageSize: number;
  total: number;
  items: InvestorWalletTransaction[];
};

export type WalletAdjustmentDirection = "Credit" | "Debit";

export type InvestorWalletAdjustmentRequest = {
  amount: number;
  currency?: string;
  direction?: WalletAdjustmentDirection;
  reason: string;
  referenceId?: string;
  idempotencyKey?: string;
};

export type InvestorWalletAdjustmentResponse = {
  summary: InvestorWalletSummary;
  transaction: InvestorWalletTransaction;
};

export type CertificateMovementType = "Issuance" | "Redemption";

export type InvestorCertificatePosition = {
  investorId: string;
  fundId: string;
  unitsBalance: number;
  totalFundUnitsOutstanding: number;
  ownershipPercentage: number;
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

export type InvestorCertificateRequestSubmit = {
  type: CertificateMovementType;
  fundId?: string;
  units: number;
  amount: number;
  currency?: string;
  referenceId?: string;
  idempotencyKey?: string;
  note?: string;
};

export type InvestorCertificateRequestRecord = {
  requestId: string;
  investorId: string;
  fundId: string;
  type: CertificateMovementType;
  units: number;
  amount: number;
  currency: string;
  status: "Submitted" | "Approved" | "Rejected" | "Executed";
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

export type {
  NavReportArtifact,
  NavReportArtifactFormat,
  NavReportDetail,
  NavReportPreviewResponse,
  NavReportsListResponse,
  NavReportSpreadsheetPreview,
  NavReportSummary,
} from "@/lib/api/nav-reports-types";
