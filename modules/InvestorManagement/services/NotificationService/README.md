# Notification Service

## Overview
This service handles all notification delivery including email, SMS, push notifications, and in-app messages using ASP.NET Core Minimal API for high throughput.

## Technology Stack
- **Framework**: ASP.NET Core Minimal API
- **Database**: PostgreSQL + Dapper
- **Communication**: gRPC + REST API
- **Event Bus**: RabbitMQ (primary trigger)
- **Queue**: Background processing with channels
- **Caching**: Redis for rate limiting

## Key Features
- Multi-channel notifications (Email, SMS, Push, In-App)
- Template management
- Batch sending
- Notification preferences
- Delivery tracking
- Rate limiting
- Retry mechanism
- Event-driven architecture

## API Endpoints

### In-app notifications (implemented)

| Method | Path | Auth |
|--------|------|------|
| GET | `/api/notifications/me` | JWT (user inbox) |
| GET | `/api/notifications/me/unread-count` | JWT |
| POST | `/api/notifications/{id}/read` | JWT |
| POST | `/api/notifications/me/read-all` | JWT |
| POST | `/api/notifications/admin/broadcast` | JWT + permission `SmartFund.Notifications.Admin` |

**Admin broadcast** (`POST /api/notifications/admin/broadcast`): JSON body with `target` = `all` | `roles` | `user`, plus `title`, `body`, `category`, `severity`. For `roles`, send `roleNames[]`. For `user`, send `userId`. For `all`, recipients come from config `Broadcast:AllUserRoles` (default `Investor`).

**Read semantics**: Rows with `recipient_type = Role` are shared for that role: if any user with that role marks the notification read, `read_at` is set for the single row and everyone in that role sees it as read. User-targeted rows (`recipient_type = User`) have per-user read state.

### Planned / other channels (not all implemented here)

```
POST /api/notifications/email
POST /api/notifications/sms
POST /api/notifications/push
...
```

### gRPC Services
```protobuf
service NotificationService {
  rpc SendEmail(EmailRequest) returns (SendResponse);
  rpc SendSMS(SMSRequest) returns (SendResponse);
  rpc SendPush(PushRequest) returns (SendResponse);
  rpc GetNotificationStatus(StatusRequest) returns (StatusResponse);
}
```

## Database Tables
- Notifications
  - NotificationId (PK)
  - InvestorId (FK)
  - Channel (Email, SMS, Push, InApp)
  - Type (Welcome, Transaction, Alert, Marketing)
  - Subject
  - Content
  - Status (Pending, Sent, Failed, Read)
  - ScheduledAt
  - SentAt
  - ReadAt
  - RetryCount

- NotificationTemplates
  - TemplateId (PK)
  - TemplateName
  - Channel
  - Subject
  - BodyTemplate
  - Variables (JSON)
  - IsActive

- NotificationPreferences
  - PreferenceId (PK)
  - InvestorId (FK)
  - EmailEnabled
  - SMSEnabled
  - PushEnabled
  - MarketingEnabled

- NotificationLogs
  - LogId (PK)
  - NotificationId (FK)
  - Event (Sent, Delivered, Failed, Opened)
  - Metadata (JSON)
  - Timestamp

## Events Subscribed
- InvestorCreated
- EkycCompleted
- PaymentCompleted
- TransactionCompleted
- ComplianceApproved
- InvestorStatusChanged
- **sentiment.shift_detected** (AI Intelligence) – consumed by `SentimentShiftDetectedConsumer`; see [Event contract: sentiment.shift_detected](#event-contract-sentimentshift_detected) below.

### Event contract: sentiment.shift_detected

When the NotificationService is implemented, it should subscribe to sentiment shift events from the AI Intelligence module to send alerts (email/push) to finance admins or relevant users.

- **Exchange**: `SFMS.AIIntelligence` (RabbitMQ topic exchange)
- **Event**: `sentiment.shift_detected`
- **Routing key pattern**: `sentiment.shift_detected.{ticker}` (e.g. `sentiment.shift_detected.TSLA`)

**Payload schema (JSON)**:

| Field               | Type   | Description                          |
|---------------------|--------|--------------------------------------|
| `event_type`        | string | `"sentiment.shift_detected"`         |
| `ticker`            | string | Ticker symbol (e.g. TSLA, AAPL)      |
| `shift_type`        | string | Direction: `bullish`, `bearish`, `neutral` |
| `magnitude`         | number | Shift magnitude (e.g. 0.45)           |
| `current_sentiment` | string | Current dominant sentiment           |
| `previous_sentiment`| string | Previous dominant sentiment          |
| `severity`          | string | `low`, `medium`, `high`               |
| `detected_at`       | string | ISO 8601 UTC (e.g. `2026-02-11T14:00:00Z`) |

**Example**:

```json
{
  "event_type": "sentiment.shift_detected",
  "ticker": "TSLA",
  "shift_type": "bearish",
  "magnitude": 0.45,
  "current_sentiment": "bearish",
  "previous_sentiment": "bullish",
  "severity": "high",
  "detected_at": "2026-02-11T14:00:00Z"
}
```

Subscribe to this event (e.g. via MassTransit) with a queue bound to the exchange using routing key `sentiment.shift_detected.#` to receive all tickers.

## Notification Types
- Welcome email after registration
- eKYC status updates
- Transaction confirmations
- Payment receipts
- Compliance alerts
- NAV updates
- Security alerts (2FA, password change)

## Performance Features
- Async processing with System.Threading.Channels
- Batch sending optimization
- Connection pooling for SMTP/SMS providers
- Stateless design
- Rate limiting per channel
- Deduplication

## External Integrations
- SMTP servers (SendGrid, AWS SES)
- SMS providers (Twilio, AWS SNS)
- Push notification services (Firebase, Apple Push)

## Rate Limiting
- Redis-based rate limiter
- Per-user limits
- Per-channel limits
- Prevents spam and abuse

## Retry Strategy
- Maximum 3 retries
- Exponential backoff
- Dead letter queue for failed notifications
- Manual retry support

## Template System
- Handlebars/Liquid template engine
- Variable substitution
- Multi-language support
- Version control

## Dependencies
- Dapper
- StackExchange.Redis
- Grpc.AspNetCore
- MassTransit
- MailKit (Email)
- Twilio SDK (SMS)
- FirebaseAdmin (Push)

## Status
Setup phase – consumers implemented:
- **MarketAlertTriggeredConsumer**: Consumes `market.alert.triggered` from SFMS.MarketData; logs alerts.
- **SentimentShiftDetectedConsumer**: Consumes `sentiment.shift_detected` from SFMS.AIIntelligence; logs and prepares alert body for future email/SMS.

Email/SMS/push sending and recipient resolution (finance admins) are TODO.
