# eKYC Service

## Overview
This service handles electronic Know Your Customer (eKYC) verification, including identity document OCR, face matching, and integration with third-party verification providers using ABP Framework.

## Technology Stack
- **Framework**: ABP Framework
- **Database**: PostgreSQL
- **Communication**: gRPC + REST API
- **Event Bus**: RabbitMQ
- **External Integration**: VNeID, AI Face Recognition, OCR services

## Key Features
- Document upload and storage
- OCR for identity cards (CMND/CCCD)
- Face matching and liveness detection
- Integration with VNeID
- eKYC status tracking
- Manual review workflow
- Retry mechanism

## API Endpoints
```
POST /api/ekyc/submit
GET  /api/ekyc/status/{investorId}
POST /api/ekyc/retry
POST /api/ekyc/manual-review
POST /api/ekyc/upload-document
GET  /api/ekyc/documents/{investorId}
```

## Database Tables
- EkycSubmissions
  - SubmissionId (PK)
  - InvestorId (FK)
  - Status (Pending, Processing, Completed, Failed, Manual Review)
  - SubmittedAt
  - CompletedAt
  - RetryCount

- EkycDocuments
  - DocumentId (PK)
  - SubmissionId (FK)
  - DocumentType (IDCard, Selfie)
  - FilePath
  - UploadedAt

- EkycResults
  - ResultId (PK)
  - SubmissionId (FK)
  - VerificationProvider
  - OCRData (JSON)
  - FaceMatchScore
  - LivenessScore
  - IsVerified
  - ErrorMessage

## Events Published
- EkycSubmitted
- EkycCompleted
- EkycFailed
- EkycRequiresManualReview

## Events Subscribed
- InvestorCreated

## Dependencies
- Volo.Abp.Domain
- Volo.Abp.EntityFrameworkCore
- Volo.Abp.EventBus.RabbitMQ
- Volo.Abp.BackgroundJobs

## External Integrations
- VNeID API
- Face Recognition Service
- OCR Service (Tesseract/Cloud Vision)

## Status
🚧 Setup phase - Not implemented yet
