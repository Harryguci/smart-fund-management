# Payment Service Integration Guide

This guide describes how to integrate and interact with the Payment Service APIs in the SmartFund platform. It covers the endpoints for initiating deposits, checking transaction status, and handling webhooks.

## Base URL
All endpoints are relative to the payment service base URL (e.g., `https://api.smartfund.com/api/payments`).

---

## 1. Endpoints

### 1.1 Initiate Deposit
Initiates a new deposit transaction and interacts with the respective payment gateway (Stripe, VNPay, Momo, etc.).

- **URL:** `/api/payments/deposit`
- **Method:** `POST`
- **Content-Type:** `application/json`

#### Request Payload (`PaymentRequestDto`)
```json
{
  "investorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 100000,
  "currency": "VND",
  "method": "CreditCard",      // Enum: CreditCard, BankTransfer, EWallet
  "provider": "Stripe",        // Enum: Stripe, VNPay, ManualBankTransfer, Momo
  "idempotencyKey": "unique-request-id" // Optional, for safely retrying
}
```

#### Response (`PaymentInitializationResponse`)
- **200 OK**: On successful initialization
```json
{
  "isSuccess": true,
  "errorMessage": null,
  "checkoutUrl": "https://checkout.stripe.com/pay/cs_test_...",
  "externalReferenceId": "pi_123456789",
  "providerData": {} // Optional data required for specific flows e.g., bank transfer details
}
```
- **400 Bad Request**: On missing/invalid fields or initialization failure. Returns the exact same `PaymentInitializationResponse` with `isSuccess = false` and `errorMessage` populated, or a generic ProblemDetails payload.

---

### 1.2 Get Transaction Status
Retrieves the current status and details of a specific payment transaction.

- **URL:** `/api/payments/{transactionId}`
- **Method:** `GET`
- **Path Parameter**: `transactionId` (Guid) - The internal UUID of the payment transaction.

#### Response (`PaymentTransaction`)
- **200 OK**:
```json
{
  "transactionId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "investorId": "1fa85f64-5717-4562-b3fc-2c963f66afa6",
  "bankAccountId": "00000000-0000-0000-0000-000000000000",
  "type": "Deposit",            // Enum: Deposit, Withdrawal
  "amount": 100000,
  "currency": "VND",
  "status": "Pending",          // Enum: Pending, Processing, Completed, Failed, Cancelled
  "method": "CreditCard",       // Enum: CreditCard, BankTransfer, EWallet
  "provider": "Stripe",         // Enum: Stripe, VNPay, ManualBankTransfer, Momo
  "idempotencyKey": "unique-request-id",
  "initiatedAt": "2026-03-09T16:00:00Z",
  "completedAt": null,
  "retryCount": 0,
  "externalTransactionId": "pi_123456789"
}
```
- **404 Not Found**: If the transaction does not exist.

---

### 1.3 Webhook Processing
Endpoint used by external payment providers (like Stripe or VNPay) to notify the Payment Service about transaction updates.

- **URL:** `/api/payments/webhook/{provider}`
- **Method:** `POST`
- **Path Parameter**: `provider` - The name of the provider (e.g., `Stripe`, `VNPay`). Must match a value in `PaymentProviderType`.
- **Headers**: Provider-specific signature headers (e.g., `Stripe-Signature`).

#### Notes
- Consumes raw request body depending on provider (e.g. JSON for Stripe).
- This endpoint will validate the webhook signature, verify the payload, and update the associated `PaymentTransaction` internal status asynchronously.

---

## 2. Models & Enums

### PaymentRequestDto
Fields required to initiate a checkout:
- **`InvestorId`** (Guid): ID of the investor making the deposit.
- **`Amount`** (decimal): The transaction amount.
- **`Currency`** (string): Currency code, defaults to "VND".
- **`Method`** (Enum): `CreditCard`, `BankTransfer`, `EWallet`.
- **`Provider`** (Enum): `Stripe`, `VNPay`, `ManualBankTransfer`, `Momo`.
- **`IdempotencyKey`** (string?): Recommended for transaction safety to prevent duplicate charges in case of retries.

### Enums Overview
- **PaymentProviderType:** `Stripe`, `VNPay`, `ManualBankTransfer`, `Momo`.
- **PaymentMethod:** `CreditCard`, `BankTransfer`, `EWallet`.
- **PaymentStatus:** `Pending` (Initial form), `Processing` (Provider acknowledged), `Completed` (Funds received), `Failed` (Card declined/error), `Cancelled` (User cancelled).
- **TransactionType:** `Deposit`, `Withdrawal`.
