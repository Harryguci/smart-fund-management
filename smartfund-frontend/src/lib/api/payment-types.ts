export enum PaymentProviderType {
  Stripe = "Stripe",
  VNPay = "VNPay",
  ManualBankTransfer = "ManualBankTransfer",
  Momo = "Momo",
  PayOS = "PayOS",
}

export enum PaymentMethod {
  CreditCard = "CreditCard",
  BankTransfer = "BankTransfer",
  EWallet = "EWallet",
}

export enum PaymentStatus {
  Pending = "Pending",
  Processing = "Processing",
  Completed = "Completed",
  Failed = "Failed",
  Cancelled = "Cancelled",
}

export enum TransactionType {
  Deposit = "Deposit",
  Withdrawal = "Withdrawal",
}

export type DepositFlow = "vietqr" | "checkout";

export type PaymentRequestDto = {
  investorId: string;
  amount: number;
  currency?: string;
  method: PaymentMethod;
  provider: PaymentProviderType;
  idempotencyKey?: string;
  depositFlow?: DepositFlow;
};

export type PaymentInitializationResponse = {
  isSuccess: boolean;
  transactionId: string;
  errorMessage?: string | null;
  checkoutUrl?: string | null;
  externalReferenceId?: string | null;
  providerData?: unknown | null;
};

export type PayOsProviderData = {
  orderCode: number;
  transferContent: string;
  qrCode?: string | null;
  checkoutUrl?: string | null;
  bankId?: string | null;
  bankName?: string | null;
  accountNumber?: string | null;
  accountName?: string | null;
  amount: number;
  currency: string;
};

export type PaymentTransaction = {
  transactionId: string;
  investorId: string;
  bankAccountId?: string | null;
  type: TransactionType;
  amount: number;
  currency: string;
  status: PaymentStatus;
  method: PaymentMethod;
  provider: PaymentProviderType;
  idempotencyKey?: string | null;
  initiatedAt: string;
  completedAt?: string | null;
  retryCount: number;
  externalTransactionId?: string | null;
  reviewedBy?: string | null;
  reviewedAt?: string | null;
  reviewNote?: string | null;
  evidenceReference?: string | null;
  payOsOrderCode?: number | null;
  transferReference?: string | null;
  depositFlow?: string | null;
  requiresManualReview?: boolean;
  providerRawStatus?: string | null;
};

export type ManualDepositReviewRequest = {
  reviewNote?: string;
  evidenceReference?: string;
};

export type RecordOfflineDepositRequest = {
  investorId: string;
  amount: number;
  currency?: string;
  reviewNote?: string;
  evidenceReference?: string;
  receivedAtUtc?: string;
  bankReference?: string;
};

export type MyDepositsQuery = {
  status?: PaymentStatus;
  fromUtc?: string;
  toUtc?: string;
  page?: number;
  pageSize?: number;
};
