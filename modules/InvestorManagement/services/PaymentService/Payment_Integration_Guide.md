# Payment Service Integration Guide

This guide describes how to integrate and interact with the Payment Service APIs in the SmartFund platform.

## Base URL

Gateway: `/api/payments/v1/*` → Payment Service `/api/payments/*`

---

## Deposit flows (PayOS)

Investors use two automatic methods (both via `provider: PayOS`):

| UI method | `depositFlow` | `method` | Behavior |
|-----------|---------------|----------|----------|
| VietQR | `vietqr` | `BankTransfer` | Returns QR / bank details in `providerData`; wallet credits on PayOS webhook |
| Pay online | `checkout` | `EWallet` | Redirects to `checkoutUrl`; return URL `/deposit/return` |

Legacy `ManualBankTransfer`, `VNPay`, and `Momo` remain in the enum for old rows. VNPay/Momo gateways register only when `PaymentProviders:UseMocks=true`.

---

## 1. Endpoints

### 1.1 Initiate Deposit

- **URL:** `POST /api/payments/deposit`
- **Auth:** JWT (investor `sub` must match `investorId`)

#### Request (`PaymentRequestDto`)

```json
{
  "investorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 100000,
  "currency": "VND",
  "method": "BankTransfer",
  "provider": "PayOS",
  "depositFlow": "vietqr",
  "idempotencyKey": "unique-request-id"
}
```

#### Response (`PaymentInitializationResponse`)

```json
{
  "isSuccess": true,
  "transactionId": "...",
  "checkoutUrl": "https://pay.payos.vn/...",
  "externalReferenceId": "1234567890",
  "providerData": {
    "orderCode": 1234567890,
    "transferContent": "SF-AB12CD34",
    "qrCode": "https://..."
  }
}
```

### 1.2 Get Transaction Status

- **URL:** `GET /api/payments/{transactionId}`

Statuses: `Pending`, `Processing`, `Completed`, `Failed`, `Cancelled`

### 1.3 PayOS Webhook

- **URL:** `POST /api/payments/webhook/PayOS`
- **Auth:** None (signature verified via PayOS checksum)
- **Header:** `x-payos-signature` (optional; body signature in payload for SDK verify)

On success → publishes `payments.deposit.confirmed` → FundBalance credits wallet.

### 1.4 Specialist review (exception queue)

- `GET /api/payments/admin/manual-deposits/pending` (alias: `/admin/deposits/pending-review`)
- `POST /api/payments/admin/manual-deposits/{id}/confirm`
- `POST /api/payments/admin/manual-deposits/{id}/reject`

Eligible: legacy manual transfers or deposits with `requiresManualReview=true` (e.g. amount mismatch).

### 1.5 Development test helper

- **URL:** `POST /api/payments/test/complete/{transactionId}` (Development only)
- Completes a pending deposit and publishes the wallet credit event (mock/E2E).

---

## Configuration (`PaymentProviders`)

```json
{
  "UseMocks": true,
  "PayOS": {
    "ClientId": "",
    "ApiKey": "",
    "ChecksumKey": "",
    "ReturnUrl": "http://localhost:3000/deposit/return",
    "CancelUrl": "http://localhost:3000/deposit/cancel",
    "WebhookUrl": "https://your-api/api/payments/webhook/PayOS"
  }
}
```

When `ClientId`, `ApiKey`, and `ChecksumKey` are empty, PayOS runs in **mock mode** (QR image + dev test complete endpoint).

Register the webhook URL in the PayOS merchant dashboard for production.

---

## Mock webhook (development)

```bash
curl -X POST http://localhost:5007/api/payments/webhook/PayOS \
  -H "Content-Type: application/json" \
  -d '{"success":true,"data":{"orderCode":YOUR_ORDER_CODE,"amount":100000}}'
```

Or use `POST /api/payments/test/complete/{transactionId}`.
