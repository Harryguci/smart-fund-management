# Payment Service Integration Guide

This guide describes how to integrate and interact with the Payment Service APIs in the SmartFund platform.

## Base URL

Gateway: `/api/payments/v1/*` → Payment Service `/api/payments/*`

---

## Deposit flows (PayOS + specialist review)

Investors use PayOS with two UI methods. **`investorId` in requests is the investor's Identity user id (`sub` claim)**, matching FundBalance wallet keys.

| UI method | `depositFlow` | `method` | Wallet credit |
|-----------|---------------|----------|---------------|
| VietQR | `vietqr` | `BankTransfer` | PayOS webhook marks **Processing** + `requiresManualReview`; specialist must **confirm** |
| Pay online | `checkout` | `EWallet` | PayOS webhook/sync → **Completed** → automatic wallet credit |
| Offline (specialist) | `offline` | `BankTransfer` | `ManualBankTransfer` pending row → specialist **confirm** |

Legacy `ManualBankTransfer`, `VNPay`, and `Momo` remain in the enum for old rows. VNPay/Momo gateways register only when `PaymentProviders:UseMocks=true`.

### Specialist authorization

Admin routes require JWT roles: `Admin`, `admin`, `FinanceSpecialist`, `Backoffice`, `Account`, or legacy `specialist`.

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

- **checkout:** publishes `payments.deposit.confirmed` → FundBalance credits wallet.
- **vietqr:** sets `Processing` + `requiresManualReview=true`; does **not** credit wallet until specialist confirms.

### 1.4 Specialist review queue

- `GET /api/payments/admin/manual-deposits/pending` (alias: `/admin/deposits/pending-review`)
- `GET /api/payments/admin/manual-deposits/history` (alias: `/admin/deposits/history`) — `?status=&depositFlow=&page=&pageSize=`
- `POST /api/payments/admin/manual-deposits/{id}/confirm`
- `POST /api/payments/admin/manual-deposits/{id}/reject`
- `POST /api/payments/admin/deposits/offline` — record offline deposit (pending until confirm)

Eligible for confirm/reject:

- `ManualBankTransfer` with `Pending`
- `Processing` + `requiresManualReview=true` (VietQR paid, amount mismatch, etc.)

#### Record offline deposit (`RecordOfflineDepositDto`)

```json
{
  "investorId": "user-id-guid",
  "amount": 500000,
  "currency": "VND",
  "reviewNote": "Counter deposit at branch",
  "evidenceReference": "screenshot-or-bank-ref",
  "receivedAtUtc": "2026-05-19T10:00:00Z",
  "bankReference": "FT240519001"
}
```

Investor is validated via InvestorProfile internal API through the gateway:

`GET {gateway}/api/internal/investors/profiles/by-user/{userId}` with header `X-Internal-Api-Key`.

### 1.5 Development test helper

- **URL:** `POST /api/payments/test/complete/{transactionId}` (Development only)
- Completes a pending deposit and publishes the wallet credit event (mock/E2E).

---

## Configuration

### PaymentProviders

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

### InvestorProfile (offline deposit validation)

```json
{
  "InvestorProfile": {
    "BaseUrl": "http://sfms-api-gateway:8080",
    "InternalApiKey": "REDACTED_INTERNAL_API_KEY"
  }
}
```

`BaseUrl` should point at the **API gateway** (not InvestorProfile directly). Gateway route `investors-internal-service` forwards `/api/internal/investors/*` to InvestorProfileService. The internal API key must match `Registration:InternalApiKey` in InvestorProfileService.

Local dev without Docker: use `http://localhost:5000` (gateway) or `http://sfms-investor-profile-service:8080` if gateway is not running.

---

## Mock webhook (development)

```bash
curl -X POST http://localhost:5007/api/payments/webhook/PayOS \
  -H "Content-Type: application/json" \
  -d '{"success":true,"data":{"orderCode":YOUR_ORDER_CODE,"amount":100000}}'
```

For VietQR rows, the webhook moves the transaction to **Processing** (awaiting specialist). Use `POST /api/payments/admin/manual-deposits/{id}/confirm` to credit the wallet.

For checkout rows, the webhook completes and credits automatically.

Or use `POST /api/payments/test/complete/{transactionId}` in Development.
