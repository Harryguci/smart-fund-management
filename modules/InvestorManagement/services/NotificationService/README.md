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

### REST APIs
```
POST /api/notifications/email
POST /api/notifications/sms
POST /api/notifications/push
POST /api/notifications/in-app
GET  /api/notifications/{investorId}
GET  /api/notifications/{notificationId}/status
PUT  /api/notifications/{investorId}/preferences
POST /api/notifications/batch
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
🚧 Setup phase - Not implemented yet
