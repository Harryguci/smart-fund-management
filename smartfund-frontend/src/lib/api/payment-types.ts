export enum PaymentProviderType {
  Stripe = "Stripe",
  VNPay = "VNPay",
  ManualBankTransfer = "ManualBankTransfer",
  Momo = "Momo",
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

export type PaymentRequestDto = {
  investorId: string;
  amount: number;
  currency?: string;
  method: PaymentMethod;
  provider: PaymentProviderType;
  idempotencyKey?: string;
};

export type PaymentInitializationResponse = {
  isSuccess: boolean;
  errorMessage?: string | null;
  checkoutUrl?: string | null;
  externalReferenceId?: string | null;
  providerData?: any | null;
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
};
