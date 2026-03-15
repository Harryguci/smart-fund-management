import { apiRequest } from "./http";
import {
  PaymentInitializationResponse,
  PaymentRequestDto,
  PaymentTransaction,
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
