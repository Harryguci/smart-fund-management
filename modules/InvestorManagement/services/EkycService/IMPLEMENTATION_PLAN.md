# EkycService - Complete Implementation Plan

**Service**: eKYC Service (Electronic Know Your Customer)
**Module**: InvestorManagement
**Status**: Phase 1 Complete ✅ | Phase 2-6 Pending 🚧
**Created**: January 11, 2026

---

## Table of Contents

1. [Overview](#overview)
2. [Service Requirements](#service-requirements)
3. [Architecture](#architecture)
4. [Implementation Phases](#implementation-phases)
5. [Detailed Implementation Steps](#detailed-implementation-steps)
6. [Testing Strategy](#testing-strategy)
7. [Deployment Checklist](#deployment-checklist)

---

## Overview

### Purpose
The EkycService handles electronic Know Your Customer (eKYC) verification for the Smart Fund Management System (SFMS). It processes identity documents, performs face matching, integrates with third-party verification providers (VNeID), and manages the entire KYC workflow including manual review processes.

### Business Value
- **Regulatory Compliance**: Ensures AML/KYC compliance for investor onboarding
- **Automation**: Reduces manual verification time from days to minutes
- **Security**: Leverages AI-powered document verification and liveness detection
- **Integration**: Seamlessly connects with Vietnam's national eID system (VNeID)

### Dependencies
- **Depends On**: IdentityService (authentication)
- **Integrates With**: InvestorProfileService (updates investor status post-verification)
- **External Services**: VNeID, OCR providers, Face Recognition services

---

## Service Requirements

### Functional Requirements

#### Core Features
1. **Document Upload & Storage**
   - Support for ID cards (CMND/CCCD - Vietnamese identity cards)
   - Selfie photo capture
   - Secure document storage
   - File format validation (JPEG, PNG, PDF)
   - File size limits (max 10MB per document)

2. **OCR (Optical Character Recognition)**
   - Extract data from Vietnamese ID cards
   - Parse: Full name, ID number, Date of birth, Address, Issue date, Expiry date
   - Validate extracted data format
   - Confidence score calculation

3. **Face Matching & Liveness Detection**
   - Compare selfie with ID card photo
   - Liveness detection to prevent spoofing
   - Match confidence scoring
   - Anti-fraud checks

4. **VNeID Integration**
   - Authenticate with VNeID API
   - Submit verification requests
   - Retrieve verification results
   - Handle VNeID webhooks

5. **eKYC Status Tracking**
   - Real-time status updates
   - Status history logging
   - Investor notification on status changes
   - Dashboard for admin monitoring

6. **Manual Review Workflow**
   - Queue submissions requiring manual review
   - Admin interface for reviewers
   - Approval/rejection with comments
   - Audit trail for decisions

7. **Retry Mechanism**
   - Automatic retry for transient failures
   - Exponential backoff strategy
   - Maximum retry limit (3 attempts)
   - Manual retry option

### Non-Functional Requirements

#### Performance
- **Response Time**: < 3 seconds for API calls (excluding external service calls)
- **Document Processing**: < 30 seconds for OCR + face matching
- **Throughput**: Support 1000 concurrent submissions
- **Storage**: Efficient document storage with compression

#### Security
- **Data Encryption**: All documents encrypted at rest (AES-256)
- **Transport Security**: TLS 1.3 for all communications
- **Access Control**: Role-based permissions (Admin, Reviewer, Investor)
- **Data Retention**: Comply with data protection regulations
- **PII Protection**: Mask sensitive data in logs

#### Reliability
- **Availability**: 99.9% uptime SLA
- **Disaster Recovery**: Database backups every 6 hours
- **Monitoring**: Real-time health checks
- **Alerting**: Immediate notification on failures

#### Scalability
- **Horizontal Scaling**: Stateless service design
- **Database**: PostgreSQL with connection pooling
- **Caching**: Redis for session/status caching
- **Load Balancing**: Support for multiple instances

---

## Architecture

### Technology Stack

| Layer | Technology | Purpose |
|-------|-----------|---------|
| Framework | ABP Framework 10.0.1 | DDD architecture, audit logging |
| Language | C# / .NET 10 | Backend development |
| Database | PostgreSQL | Primary data store |
| ORM | Entity Framework Core | Data access |
| Event Bus | RabbitMQ | Asynchronous messaging |
| Caching | Redis (future) | Performance optimization |
| Storage | File System / S3 (future) | Document storage |
| API | REST + Swagger | External interface |
| Auth | OpenIddict / JWT | Authentication |

### Service Boundaries

```
┌─────────────────────────────────────────────────────────────┐
│                       EkycService                            │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌────────────────┐  ┌──────────────┐  ┌─────────────────┐ │
│  │  Document      │  │  Verification │  │  Manual Review  │ │
│  │  Management    │  │  Processing   │  │  Workflow       │ │
│  └────────────────┘  └──────────────┘  └─────────────────┘ │
│                                                              │
│  ┌────────────────────────────────────────────────────────┐ │
│  │              External Integrations                      │ │
│  │  • VNeID API       • OCR Service    • Face Recognition │ │
│  └────────────────────────────────────────────────────────┘ │
│                                                              │
│  ┌────────────────────────────────────────────────────────┐ │
│  │                Event Publishing                         │ │
│  │  • EkycSubmitted  • EkycCompleted  • EkycFailed        │ │
│  └────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

### Database Schema

#### Tables

**1. EkycSubmissions** (Aggregate Root)
```sql
CREATE TABLE "AppEkycSubmissions" (
    "Id" UUID PRIMARY KEY,
    "InvestorId" UUID NOT NULL,
    "Status" INT NOT NULL, -- Pending, Processing, Completed, Failed, ManualReview
    "SubmittedAt" TIMESTAMP NOT NULL,
    "CompletedAt" TIMESTAMP NULL,
    "RetryCount" INT NOT NULL DEFAULT 0,
    "ErrorMessage" TEXT NULL,
    "ReviewNotes" TEXT NULL,
    "ReviewedBy" UUID NULL,
    "ReviewedAt" TIMESTAMP NULL,
    -- Audit fields (from FullAuditedAggregateRoot)
    "CreationTime" TIMESTAMP NOT NULL,
    "CreatorId" UUID NULL,
    "LastModificationTime" TIMESTAMP NULL,
    "LastModifierId" UUID NULL,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeleterId" UUID NULL,
    "DeletionTime" TIMESTAMP NULL
);

CREATE INDEX "IX_EkycSubmissions_InvestorId" ON "AppEkycSubmissions" ("InvestorId");
CREATE INDEX "IX_EkycSubmissions_Status" ON "AppEkycSubmissions" ("Status");
CREATE INDEX "IX_EkycSubmissions_SubmittedAt" ON "AppEkycSubmissions" ("SubmittedAt");
```

**2. EkycDocuments**
```sql
CREATE TABLE "AppEkycDocuments" (
    "Id" UUID PRIMARY KEY,
    "SubmissionId" UUID NOT NULL,
    "DocumentType" INT NOT NULL, -- IDCardFront, IDCardBack, Selfie
    "FilePath" TEXT NOT NULL,
    "FileName" TEXT NOT NULL,
    "FileSize" BIGINT NOT NULL,
    "MimeType" VARCHAR(100) NOT NULL,
    "UploadedAt" TIMESTAMP NOT NULL,
    CONSTRAINT "FK_EkycDocuments_Submissions" FOREIGN KEY ("SubmissionId")
        REFERENCES "AppEkycSubmissions" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_EkycDocuments_SubmissionId" ON "AppEkycDocuments" ("SubmissionId");
```

**3. EkycResults**
```sql
CREATE TABLE "AppEkycResults" (
    "Id" UUID PRIMARY KEY,
    "SubmissionId" UUID NOT NULL,
    "VerificationProvider" INT NOT NULL, -- VNeID, Internal, Manual
    "OCRData" JSONB NULL, -- Extracted ID card data
    "FaceMatchScore" DECIMAL(5,4) NULL, -- 0.0000 to 1.0000
    "LivenessScore" DECIMAL(5,4) NULL,
    "IsVerified" BOOLEAN NOT NULL,
    "VerificationMessage" TEXT NULL,
    "ProcessedAt" TIMESTAMP NOT NULL,
    CONSTRAINT "FK_EkycResults_Submissions" FOREIGN KEY ("SubmissionId")
        REFERENCES "AppEkycSubmissions" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_EkycResults_SubmissionId" ON "AppEkycResults" ("SubmissionId");
CREATE INDEX "IX_EkycResults_IsVerified" ON "AppEkycResults" ("IsVerified");
```

### API Endpoints

#### Public Endpoints (Investor-facing)
```
POST   /api/ekyc/submit                    - Submit new eKYC request
POST   /api/ekyc/upload-document           - Upload identity document
GET    /api/ekyc/status/{investorId}       - Get verification status
POST   /api/ekyc/retry                     - Retry failed verification
GET    /api/ekyc/documents/{investorId}    - Get uploaded documents
```

#### Admin Endpoints (Internal)
```
GET    /api/ekyc/submissions               - List all submissions (paginated)
GET    /api/ekyc/submissions/{id}          - Get submission details
POST   /api/ekyc/manual-review/{id}        - Submit manual review decision
GET    /api/ekyc/pending-reviews           - Get submissions pending review
PUT    /api/ekyc/submissions/{id}/status   - Update submission status
GET    /api/ekyc/statistics                - Get verification statistics
```

### Events

#### Published Events
```csharp
// When investor submits eKYC request
EkycSubmittedEvent {
    Guid SubmissionId,
    Guid InvestorId,
    DateTime SubmittedAt
}

// When verification completes successfully
EkycCompletedEvent {
    Guid SubmissionId,
    Guid InvestorId,
    bool IsVerified,
    decimal FaceMatchScore,
    DateTime CompletedAt
}

// When verification fails
EkycFailedEvent {
    Guid SubmissionId,
    Guid InvestorId,
    string ErrorMessage,
    int RetryCount,
    DateTime FailedAt
}

// When manual review is required
EkycRequiresManualReviewEvent {
    Guid SubmissionId,
    Guid InvestorId,
    string Reason,
    DateTime RequestedAt
}

// When manual review is completed
EkycManualReviewCompletedEvent {
    Guid SubmissionId,
    Guid InvestorId,
    bool Approved,
    Guid ReviewerId,
    string ReviewNotes,
    DateTime ReviewedAt
}
```

#### Subscribed Events
```csharp
// From InvestorProfileService
InvestorCreatedEvent {
    Guid InvestorId,
    string Email,
    DateTime CreatedAt
}
// Action: Initialize eKYC eligibility
```

---

## Implementation Phases

### Phase 1: Project Setup ✅ COMPLETED
**Status**: ✅ Complete
**Duration**: 1 hour
**Completion Date**: January 11, 2026

- [x] Create ABP service project
- [x] Configure database connection
- [x] Configure RabbitMQ integration
- [x] Set up ports (44368 HTTPS, 5130 HTTP)
- [x] Add module dependencies

**Deliverables**:
- ✅ Working project structure
- ✅ Configuration files updated
- ✅ RabbitMQ module integrated

---

### Phase 2: Domain Layer Implementation 🚧 NEXT
**Status**: 🚧 Pending
**Estimated Duration**: 3 hours

#### 2.1 Domain.Shared Layer
- [ ] Create `EkycSubmissionStatus` enum
- [ ] Create `DocumentType` enum
- [ ] Create `VerificationProvider` enum
- [ ] Create `EkycConsts` class
- [ ] Create `EkycErrorCodes` class

#### 2.2 Domain Layer - Entities
- [ ] Create `EkycSubmission` aggregate root
- [ ] Create `EkycDocument` entity
- [ ] Create `EkycResult` entity
- [ ] Implement business rules and validations
- [ ] Add entity relationships

#### 2.3 Domain Layer - Value Objects
- [ ] Create `OCRData` value object
- [ ] Create `FaceMatchResult` value object
- [ ] Create `DocumentMetadata` value object

#### 2.4 Domain Layer - Events
- [ ] Create `EkycSubmittedEvent`
- [ ] Create `EkycCompletedEvent`
- [ ] Create `EkycFailedEvent`
- [ ] Create `EkycRequiresManualReviewEvent`
- [ ] Create `EkycManualReviewCompletedEvent`

#### 2.5 Domain Layer - Repositories
- [ ] Create `IEkycSubmissionRepository` interface
- [ ] Define custom query methods

#### 2.6 Domain Layer - External Service Interfaces
- [ ] Create `IVNeIDService` interface
- [ ] Create `IOcrService` interface
- [ ] Create `IFaceRecognitionService` interface
- [ ] Create `IDocumentStorageService` interface

**Deliverables**:
- Domain entities with business logic
- Domain events for all state changes
- Repository interfaces
- External service contracts

---

### Phase 3: Application Layer Implementation 🚧
**Status**: 🚧 Pending
**Estimated Duration**: 4 hours

#### 3.1 Application.Contracts - DTOs
- [ ] Create `EkycSubmissionDto`
- [ ] Create `CreateEkycSubmissionDto`
- [ ] Create `EkycDocumentDto`
- [ ] Create `UploadDocumentDto`
- [ ] Create `EkycResultDto`
- [ ] Create `ManualReviewDto`
- [ ] Create `RetrySubmissionDto`
- [ ] Create `EkycStatusDto`

#### 3.2 Application.Contracts - Service Interfaces
- [ ] Create `IEkycAppService` interface
- [ ] Create `IEkycDocumentAppService` interface
- [ ] Create `IEkycAdminAppService` interface
- [ ] Define all service methods

#### 3.3 Application - Service Implementation
- [ ] Implement `EkycAppService`
  - [ ] SubmitAsync
  - [ ] GetStatusAsync
  - [ ] RetryAsync
  - [ ] GetDocumentsAsync
- [ ] Implement `EkycDocumentAppService`
  - [ ] UploadDocumentAsync
  - [ ] DeleteDocumentAsync
  - [ ] DownloadDocumentAsync
- [ ] Implement `EkycAdminAppService`
  - [ ] GetSubmissionsAsync (paginated)
  - [ ] GetSubmissionDetailsAsync
  - [ ] SubmitManualReviewAsync
  - [ ] GetPendingReviewsAsync
  - [ ] GetStatisticsAsync

#### 3.4 Application - AutoMapper Configuration
- [ ] Configure `EkycSubmission` → `EkycSubmissionDto`
- [ ] Configure `EkycDocument` → `EkycDocumentDto`
- [ ] Configure `EkycResult` → `EkycResultDto`
- [ ] Configure DTO mappings

#### 3.5 Application - Background Jobs
- [ ] Create `EkycProcessingJob` (process submitted eKYC)
- [ ] Create `EkycRetryJob` (retry failed submissions)
- [ ] Configure job execution

#### 3.6 Application - Event Handlers
- [ ] Create `InvestorCreatedEventHandler`
- [ ] Publish distributed events

**Deliverables**:
- Complete application services
- DTOs for all operations
- Background jobs for async processing
- Event handlers

---

### Phase 4: Infrastructure Layer Implementation 🚧
**Status**: 🚧 Pending
**Estimated Duration**: 4 hours

#### 4.1 EntityFrameworkCore - DbContext
- [ ] Update `EkycServiceDbContext`
- [ ] Add `DbSet<EkycSubmission>`
- [ ] Add `DbSet<EkycDocument>`
- [ ] Add `DbSet<EkycResult>`

#### 4.2 EntityFrameworkCore - Entity Configurations
- [ ] Create `EkycSubmissionConfiguration`
- [ ] Create `EkycDocumentConfiguration`
- [ ] Create `EkycResultConfiguration`
- [ ] Configure relationships and indexes

#### 4.3 EntityFrameworkCore - Repository Implementation
- [ ] Implement `EfCoreEkycSubmissionRepository`
  - [ ] FindByInvestorIdAsync
  - [ ] GetPendingReviewsAsync
  - [ ] GetByStatusAsync
  - [ ] UpdateStatusAsync

#### 4.4 External Service Stubs (for testing)
- [ ] Create `VNeIDServiceStub` (temporary)
- [ ] Create `OcrServiceStub` (temporary)
- [ ] Create `FaceRecognitionServiceStub` (temporary)
- [ ] Create `DocumentStorageServiceStub` (file system)

**Deliverables**:
- Database context configured
- Repository implementations
- Service stubs for testing

---

### Phase 5: HTTP API Layer Implementation 🚧
**Status**: 🚧 Pending
**Estimated Duration**: 3 hours

#### 5.1 HttpApi - Controllers
- [ ] Create `EkycController`
  - [ ] POST /api/ekyc/submit
  - [ ] GET /api/ekyc/status/{investorId}
  - [ ] POST /api/ekyc/retry
  - [ ] GET /api/ekyc/documents/{investorId}
- [ ] Create `EkycDocumentController`
  - [ ] POST /api/ekyc/upload-document (with file upload)
  - [ ] DELETE /api/ekyc/documents/{id}
  - [ ] GET /api/ekyc/documents/{id}/download
- [ ] Create `EkycAdminController`
  - [ ] GET /api/ekyc/admin/submissions
  - [ ] GET /api/ekyc/admin/submissions/{id}
  - [ ] POST /api/ekyc/admin/manual-review/{id}
  - [ ] GET /api/ekyc/admin/pending-reviews
  - [ ] GET /api/ekyc/admin/statistics

#### 5.2 HttpApi - File Upload Handling
- [ ] Configure multipart form data
- [ ] Implement file validation
- [ ] Handle large file uploads

#### 5.3 HttpApi - Error Handling
- [ ] Create custom exception filters
- [ ] Implement error response DTOs
- [ ] Add validation error handling

#### 5.4 HttpApi - Swagger Documentation
- [ ] Add XML comments
- [ ] Configure Swagger examples
- [ ] Document file upload endpoints

**Deliverables**:
- REST API controllers
- File upload support
- Comprehensive Swagger documentation

---

### Phase 6: Database Migrations & Testing 🚧
**Status**: 🚧 Pending
**Estimated Duration**: 3 hours

#### 6.1 Database Migrations
- [ ] Create initial migration
- [ ] Review migration scripts
- [ ] Test migration rollback
- [ ] Seed test data

#### 6.2 Build & Compilation
- [ ] Build all projects
- [ ] Fix compilation errors
- [ ] Resolve dependencies

#### 6.3 Database Setup
- [ ] Run DbMigrator
- [ ] Verify database schema
- [ ] Check seed data

#### 6.4 Service Testing
- [ ] Start service (HttpApi.Host)
- [ ] Test Swagger UI access
- [ ] Test API endpoints
- [ ] Verify RabbitMQ connection
- [ ] Check event publishing

#### 6.5 Integration Testing
- [ ] Test document upload
- [ ] Test eKYC submission flow
- [ ] Test status retrieval
- [ ] Test manual review workflow
- [ ] Test retry mechanism

#### 6.6 Unit Testing
- [ ] Write domain layer tests
- [ ] Write application layer tests
- [ ] Write repository tests
- [ ] Achieve >80% code coverage

**Deliverables**:
- Working database with migrations
- Fully functional service
- Comprehensive test suite
- Test reports

---

## Detailed Implementation Steps

### Phase 2 Details: Domain Layer

#### Step 2.1: Create Enums (Domain.Shared)

**File**: `src/EkycService.Domain.Shared/Ekyc/EkycSubmissionStatus.cs`
```csharp
namespace EkycService.Ekyc;

public enum EkycSubmissionStatus
{
    /// <summary>
    /// Submission created, waiting to be processed
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Currently being processed (OCR, face matching, etc.)
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Verification completed successfully
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Verification failed (technical error or verification failure)
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Requires manual review by compliance team
    /// </summary>
    ManualReview = 4,

    /// <summary>
    /// Cancelled by user or system
    /// </summary>
    Cancelled = 5
}
```

**File**: `src/EkycService.Domain.Shared/Ekyc/DocumentType.cs`
```csharp
namespace EkycService.Ekyc;

public enum DocumentType
{
    /// <summary>
    /// Front side of ID card (CMND/CCCD)
    /// </summary>
    IDCardFront = 1,

    /// <summary>
    /// Back side of ID card (CMND/CCCD)
    /// </summary>
    IDCardBack = 2,

    /// <summary>
    /// Selfie photo for face matching
    /// </summary>
    Selfie = 3
}
```

**File**: `src/EkycService.Domain.Shared/Ekyc/VerificationProvider.cs`
```csharp
namespace EkycService.Ekyc;

public enum VerificationProvider
{
    /// <summary>
    /// Vietnam National eID system
    /// </summary>
    VNeID = 1,

    /// <summary>
    /// Internal verification using OCR + face matching
    /// </summary>
    Internal = 2,

    /// <summary>
    /// Manual verification by compliance team
    /// </summary>
    Manual = 3
}
```

**File**: `src/EkycService.Domain.Shared/Ekyc/EkycConsts.cs`
```csharp
namespace EkycService.Ekyc;

public static class EkycConsts
{
    // Document constraints
    public const long MaxFileSizeInBytes = 10 * 1024 * 1024; // 10MB
    public const int MaxDocumentsPerSubmission = 3;

    // Allowed file types
    public static readonly string[] AllowedMimeTypes =
    {
        "image/jpeg",
        "image/png",
        "image/jpg",
        "application/pdf"
    };

    public static readonly string[] AllowedFileExtensions =
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".pdf"
    };

    // Verification thresholds
    public const decimal MinFaceMatchScore = 0.80M; // 80%
    public const decimal MinLivenessScore = 0.75M;  // 75%

    // Retry configuration
    public const int MaxRetryAttempts = 3;
    public const int RetryDelayInSeconds = 60;

    // Field lengths
    public const int MaxErrorMessageLength = 2000;
    public const int MaxReviewNotesLength = 5000;
    public const int MaxFilePathLength = 500;
    public const int MaxFileNameLength = 255;
}
```

**File**: `src/EkycService.Domain.Shared/Ekyc/EkycErrorCodes.cs`
```csharp
namespace EkycService.Ekyc;

public static class EkycErrorCodes
{
    public const string SubmissionNotFound = "Ekyc:001";
    public const string InvalidDocumentType = "Ekyc:002";
    public const string FileSizeExceeded = "Ekyc:003";
    public const string InvalidFileFormat = "Ekyc:004";
    public const string MaxRetryExceeded = "Ekyc:005";
    public const string DuplicateSubmission = "Ekyc:006";
    public const string VNeIDServiceUnavailable = "Ekyc:007";
    public const string OcrFailed = "Ekyc:008";
    public const string FaceMatchFailed = "Ekyc:009";
    public const string InvalidStatus = "Ekyc:010";
    public const string UnauthorizedAccess = "Ekyc:011";
}
```

#### Step 2.2: Create Entities (Domain)

**File**: `src/EkycService.Domain/Ekyc/EkycSubmission.cs`
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace EkycService.Ekyc;

public class EkycSubmission : FullAuditedAggregateRoot<Guid>
{
    public Guid InvestorId { get; private set; }
    public EkycSubmissionStatus Status { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? ReviewNotes { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    // Navigation properties
    public virtual ICollection<EkycDocument> Documents { get; private set; }
    public virtual ICollection<EkycResult> Results { get; private set; }

    // Private constructor for EF Core
    private EkycSubmission()
    {
        Documents = new List<EkycDocument>();
        Results = new List<EkycResult>();
    }

    // Public constructor for creating new submissions
    public EkycSubmission(
        Guid id,
        Guid investorId) : base(id)
    {
        InvestorId = investorId;
        Status = EkycSubmissionStatus.Pending;
        SubmittedAt = DateTime.UtcNow;
        RetryCount = 0;
        Documents = new List<EkycDocument>();
        Results = new List<EkycResult>();
    }

    // Business methods
    public void StartProcessing()
    {
        if (Status != EkycSubmissionStatus.Pending && Status != EkycSubmissionStatus.Failed)
        {
            throw new BusinessException(EkycErrorCodes.InvalidStatus)
                .WithData("CurrentStatus", Status);
        }

        Status = EkycSubmissionStatus.Processing;
    }

    public void Complete(bool isVerified)
    {
        if (Status != EkycSubmissionStatus.Processing)
        {
            throw new BusinessException(EkycErrorCodes.InvalidStatus)
                .WithData("CurrentStatus", Status);
        }

        Status = EkycSubmissionStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    public void Fail(string errorMessage)
    {
        Check.NotNullOrWhiteSpace(errorMessage, nameof(errorMessage));

        Status = EkycSubmissionStatus.Failed;
        ErrorMessage = errorMessage.Truncate(EkycConsts.MaxErrorMessageLength);
    }

    public void RequireManualReview(string reason)
    {
        Check.NotNullOrWhiteSpace(reason, nameof(reason));

        Status = EkycSubmissionStatus.ManualReview;
        ErrorMessage = reason.Truncate(EkycConsts.MaxErrorMessageLength);
    }

    public void CompleteManualReview(bool approved, Guid reviewerId, string? notes = null)
    {
        if (Status != EkycSubmissionStatus.ManualReview)
        {
            throw new BusinessException(EkycErrorCodes.InvalidStatus)
                .WithData("CurrentStatus", Status);
        }

        Status = approved ? EkycSubmissionStatus.Completed : EkycSubmissionStatus.Failed;
        ReviewedBy = reviewerId;
        ReviewedAt = DateTime.UtcNow;
        ReviewNotes = notes?.Truncate(EkycConsts.MaxReviewNotesLength);

        if (approved)
        {
            CompletedAt = DateTime.UtcNow;
        }
    }

    public void IncrementRetryCount()
    {
        if (RetryCount >= EkycConsts.MaxRetryAttempts)
        {
            throw new BusinessException(EkycErrorCodes.MaxRetryExceeded)
                .WithData("MaxRetries", EkycConsts.MaxRetryAttempts);
        }

        RetryCount++;
        Status = EkycSubmissionStatus.Pending;
        ErrorMessage = null;
    }

    public void Cancel()
    {
        if (Status == EkycSubmissionStatus.Completed)
        {
            throw new BusinessException(EkycErrorCodes.InvalidStatus)
                .WithData("CurrentStatus", Status);
        }

        Status = EkycSubmissionStatus.Cancelled;
    }

    public void AddDocument(EkycDocument document)
    {
        Check.NotNull(document, nameof(document));

        if (Documents.Count >= EkycConsts.MaxDocumentsPerSubmission)
        {
            throw new BusinessException("Ekyc:MaxDocuments")
                .WithData("MaxDocuments", EkycConsts.MaxDocumentsPerSubmission);
        }

        // Check for duplicate document type
        if (Documents.Any(d => d.DocumentType == document.DocumentType))
        {
            throw new BusinessException("Ekyc:DuplicateDocumentType")
                .WithData("DocumentType", document.DocumentType);
        }

        Documents.Add(document);
    }

    public void AddResult(EkycResult result)
    {
        Check.NotNull(result, nameof(result));
        Results.Add(result);
    }

    public bool HasAllRequiredDocuments()
    {
        return Documents.Any(d => d.DocumentType == DocumentType.IDCardFront) &&
               Documents.Any(d => d.DocumentType == DocumentType.IDCardBack) &&
               Documents.Any(d => d.DocumentType == DocumentType.Selfie);
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/EkycDocument.cs`
```csharp
using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace EkycService.Ekyc;

public class EkycDocument : Entity<Guid>
{
    public Guid SubmissionId { get; private set; }
    public DocumentType DocumentType { get; private set; }
    public string FilePath { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public string MimeType { get; private set; } = string.Empty;
    public DateTime UploadedAt { get; private set; }

    // Navigation property
    public virtual EkycSubmission? Submission { get; private set; }

    // Private constructor for EF Core
    private EkycDocument() { }

    public EkycDocument(
        Guid id,
        Guid submissionId,
        DocumentType documentType,
        string filePath,
        string fileName,
        long fileSize,
        string mimeType) : base(id)
    {
        SubmissionId = submissionId;
        DocumentType = documentType;
        SetFilePath(filePath);
        SetFileName(fileName);
        SetFileSize(fileSize);
        SetMimeType(mimeType);
        UploadedAt = DateTime.UtcNow;
    }

    private void SetFilePath(string filePath)
    {
        FilePath = Check.NotNullOrWhiteSpace(
            filePath,
            nameof(filePath),
            EkycConsts.MaxFilePathLength);
    }

    private void SetFileName(string fileName)
    {
        FileName = Check.NotNullOrWhiteSpace(
            fileName,
            nameof(fileName),
            EkycConsts.MaxFileNameLength);
    }

    private void SetFileSize(long fileSize)
    {
        if (fileSize <= 0)
        {
            throw new ArgumentException("File size must be greater than 0", nameof(fileSize));
        }

        if (fileSize > EkycConsts.MaxFileSizeInBytes)
        {
            throw new BusinessException(EkycErrorCodes.FileSizeExceeded)
                .WithData("MaxSize", EkycConsts.MaxFileSizeInBytes)
                .WithData("ActualSize", fileSize);
        }

        FileSize = fileSize;
    }

    private void SetMimeType(string mimeType)
    {
        Check.NotNullOrWhiteSpace(mimeType, nameof(mimeType));

        if (!EkycConsts.AllowedMimeTypes.Contains(mimeType))
        {
            throw new BusinessException(EkycErrorCodes.InvalidFileFormat)
                .WithData("MimeType", mimeType)
                .WithData("AllowedTypes", string.Join(", ", EkycConsts.AllowedMimeTypes));
        }

        MimeType = mimeType;
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/EkycResult.cs`
```csharp
using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace EkycService.Ekyc;

public class EkycResult : Entity<Guid>
{
    public Guid SubmissionId { get; private set; }
    public VerificationProvider VerificationProvider { get; private set; }
    public string? OCRDataJson { get; private set; } // Stored as JSON
    public decimal? FaceMatchScore { get; private set; }
    public decimal? LivenessScore { get; private set; }
    public bool IsVerified { get; private set; }
    public string? VerificationMessage { get; private set; }
    public DateTime ProcessedAt { get; private set; }

    // Navigation property
    public virtual EkycSubmission? Submission { get; private set; }

    // Private constructor for EF Core
    private EkycResult() { }

    public EkycResult(
        Guid id,
        Guid submissionId,
        VerificationProvider provider,
        bool isVerified,
        string? verificationMessage = null) : base(id)
    {
        SubmissionId = submissionId;
        VerificationProvider = provider;
        IsVerified = isVerified;
        VerificationMessage = verificationMessage?.Truncate(EkycConsts.MaxErrorMessageLength);
        ProcessedAt = DateTime.UtcNow;
    }

    public void SetOCRData(string ocrDataJson)
    {
        OCRDataJson = Check.NotNullOrWhiteSpace(ocrDataJson, nameof(ocrDataJson));
    }

    public void SetFaceMatchScore(decimal score)
    {
        if (score < 0 || score > 1)
        {
            throw new ArgumentException("Face match score must be between 0 and 1", nameof(score));
        }

        FaceMatchScore = score;
    }

    public void SetLivenessScore(decimal score)
    {
        if (score < 0 || score > 1)
        {
            throw new ArgumentException("Liveness score must be between 0 and 1", nameof(score));
        }

        LivenessScore = score;
    }

    public bool MeetsFaceMatchThreshold()
    {
        return FaceMatchScore.HasValue && FaceMatchScore.Value >= EkycConsts.MinFaceMatchScore;
    }

    public bool MeetsLivenessThreshold()
    {
        return LivenessScore.HasValue && LivenessScore.Value >= EkycConsts.MinLivenessScore;
    }
}
```

#### Step 2.3: Create Value Objects (Domain)

**File**: `src/EkycService.Domain/Ekyc/OCRData.cs`
```csharp
using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Values;

namespace EkycService.Ekyc;

public class OCRData : ValueObject
{
    public string FullName { get; private set; } = string.Empty;
    public string IDNumber { get; private set; } = string.Empty;
    public DateTime DateOfBirth { get; private set; }
    public string Gender { get; private set; } = string.Empty;
    public string Nationality { get; private set; } = string.Empty;
    public string PlaceOfOrigin { get; private set; } = string.Empty;
    public string PlaceOfResidence { get; private set; } = string.Empty;
    public DateTime IssueDate { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public decimal Confidence { get; private set; }

    private OCRData() { }

    public OCRData(
        string fullName,
        string idNumber,
        DateTime dateOfBirth,
        string gender,
        string nationality,
        string placeOfOrigin,
        string placeOfResidence,
        DateTime issueDate,
        DateTime? expiryDate,
        decimal confidence)
    {
        FullName = Check.NotNullOrWhiteSpace(fullName, nameof(fullName));
        IDNumber = Check.NotNullOrWhiteSpace(idNumber, nameof(idNumber));
        DateOfBirth = dateOfBirth;
        Gender = Check.NotNullOrWhiteSpace(gender, nameof(gender));
        Nationality = Check.NotNullOrWhiteSpace(nationality, nameof(nationality));
        PlaceOfOrigin = Check.NotNullOrWhiteSpace(placeOfOrigin, nameof(placeOfOrigin));
        PlaceOfResidence = Check.NotNullOrWhiteSpace(placeOfResidence, nameof(placeOfResidence));
        IssueDate = issueDate;
        ExpiryDate = expiryDate;
        Confidence = confidence;

        ValidateConfidence(confidence);
    }

    private void ValidateConfidence(decimal confidence)
    {
        if (confidence < 0 || confidence > 1)
        {
            throw new ArgumentException("Confidence must be between 0 and 1", nameof(confidence));
        }
    }

    public bool IsHighConfidence() => Confidence >= 0.90M;

    public bool IsExpired() => ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return FullName;
        yield return IDNumber;
        yield return DateOfBirth;
        yield return Gender;
        yield return Nationality;
        yield return PlaceOfOrigin;
        yield return PlaceOfResidence;
        yield return IssueDate;
        yield return ExpiryDate ?? DateTime.MinValue;
        yield return Confidence;
    }
}
```

#### Step 2.4: Create Domain Events (Domain)

**File**: `src/EkycService.Domain/Ekyc/Events/EkycSubmittedEvent.cs`
```csharp
using System;

namespace EkycService.Ekyc.Events;

[Serializable]
public class EkycSubmittedEvent
{
    public Guid SubmissionId { get; set; }
    public Guid InvestorId { get; set; }
    public DateTime SubmittedAt { get; set; }

    public EkycSubmittedEvent(Guid submissionId, Guid investorId, DateTime submittedAt)
    {
        SubmissionId = submissionId;
        InvestorId = investorId;
        SubmittedAt = submittedAt;
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/Events/EkycCompletedEvent.cs`
```csharp
using System;

namespace EkycService.Ekyc.Events;

[Serializable]
public class EkycCompletedEvent
{
    public Guid SubmissionId { get; set; }
    public Guid InvestorId { get; set; }
    public bool IsVerified { get; set; }
    public decimal? FaceMatchScore { get; set; }
    public DateTime CompletedAt { get; set; }

    public EkycCompletedEvent(
        Guid submissionId,
        Guid investorId,
        bool isVerified,
        decimal? faceMatchScore,
        DateTime completedAt)
    {
        SubmissionId = submissionId;
        InvestorId = investorId;
        IsVerified = isVerified;
        FaceMatchScore = faceMatchScore;
        CompletedAt = completedAt;
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/Events/EkycFailedEvent.cs`
```csharp
using System;

namespace EkycService.Ekyc.Events;

[Serializable]
public class EkycFailedEvent
{
    public Guid SubmissionId { get; set; }
    public Guid InvestorId { get; set; }
    public string ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public DateTime FailedAt { get; set; }

    public EkycFailedEvent(
        Guid submissionId,
        Guid investorId,
        string errorMessage,
        int retryCount,
        DateTime failedAt)
    {
        SubmissionId = submissionId;
        InvestorId = investorId;
        ErrorMessage = errorMessage;
        RetryCount = retryCount;
        FailedAt = failedAt;
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/Events/EkycRequiresManualReviewEvent.cs`
```csharp
using System;

namespace EkycService.Ekyc.Events;

[Serializable]
public class EkycRequiresManualReviewEvent
{
    public Guid SubmissionId { get; set; }
    public Guid InvestorId { get; set; }
    public string Reason { get; set; }
    public DateTime RequestedAt { get; set; }

    public EkycRequiresManualReviewEvent(
        Guid submissionId,
        Guid investorId,
        string reason,
        DateTime requestedAt)
    {
        SubmissionId = submissionId;
        InvestorId = investorId;
        Reason = reason;
        RequestedAt = requestedAt;
    }
}
```

**File**: `src/EkycService.Domain/Ekyc/Events/EkycManualReviewCompletedEvent.cs`
```csharp
using System;

namespace EkycService.Ekyc.Events;

[Serializable]
public class EkycManualReviewCompletedEvent
{
    public Guid SubmissionId { get; set; }
    public Guid InvestorId { get; set; }
    public bool Approved { get; set; }
    public Guid ReviewerId { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime ReviewedAt { get; set; }

    public EkycManualReviewCompletedEvent(
        Guid submissionId,
        Guid investorId,
        bool approved,
        Guid reviewerId,
        string? reviewNotes,
        DateTime reviewedAt)
    {
        SubmissionId = submissionId;
        InvestorId = investorId;
        Approved = approved;
        ReviewerId = reviewerId;
        ReviewNotes = reviewNotes;
        ReviewedAt = reviewedAt;
    }
}
```

#### Step 2.5: Create Repository Interfaces (Domain)

**File**: `src/EkycService.Domain/Ekyc/IEkycSubmissionRepository.cs`
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace EkycService.Ekyc;

public interface IEkycSubmissionRepository : IRepository<EkycSubmission, Guid>
{
    Task<EkycSubmission?> FindByInvestorIdAsync(
        Guid investorId,
        CancellationToken cancellationToken = default);

    Task<List<EkycSubmission>> GetByStatusAsync(
        EkycSubmissionStatus status,
        CancellationToken cancellationToken = default);

    Task<List<EkycSubmission>> GetPendingReviewsAsync(
        int maxCount = 100,
        CancellationToken cancellationToken = default);

    Task<bool> HasPendingSubmissionAsync(
        Guid investorId,
        CancellationToken cancellationToken = default);

    Task<int> GetPendingReviewCountAsync(
        CancellationToken cancellationToken = default);

    Task<Dictionary<EkycSubmissionStatus, int>> GetStatisticsAsync(
        CancellationToken cancellationToken = default);
}
```

#### Step 2.6: Create External Service Interfaces (Domain)

**File**: `src/EkycService.Domain/Ekyc/Services/IVNeIDService.cs`
```csharp
using System;
using System.Threading.Tasks;

namespace EkycService.Ekyc.Services;

public interface IVNeIDService
{
    Task<VNeIDVerificationResult> VerifyIdentityAsync(
        string idNumber,
        string fullName,
        DateTime dateOfBirth);

    Task<bool> CheckConnectionAsync();
}

public class VNeIDVerificationResult
{
    public bool IsVerified { get; set; }
    public string? Message { get; set; }
    public decimal Confidence { get; set; }
}
```

**File**: `src/EkycService.Domain/Ekyc/Services/IOcrService.cs`
```csharp
using System.Threading.Tasks;

namespace EkycService.Ekyc.Services;

public interface IOcrService
{
    Task<OcrResult> ExtractDataFromIDCardAsync(byte[] imageData);
}

public class OcrResult
{
    public bool Success { get; set; }
    public OCRData? Data { get; set; }
    public string? ErrorMessage { get; set; }
}
```

**File**: `src/EkycService.Domain/Ekyc/Services/IFaceRecognitionService.cs`
```csharp
using System.Threading.Tasks;

namespace EkycService.Ekyc.Services;

public interface IFaceRecognitionService
{
    Task<FaceMatchResult> CompareFacesAsync(
        byte[] idCardPhoto,
        byte[] selfiePhoto);

    Task<LivenessResult> DetectLivenessAsync(byte[] selfiePhoto);
}

public class FaceMatchResult
{
    public bool IsMatch { get; set; }
    public decimal MatchScore { get; set; }
    public string? Message { get; set; }
}

public class LivenessResult
{
    public bool IsLive { get; set; }
    public decimal LivenessScore { get; set; }
    public string? Message { get; set; }
}
```

**File**: `src/EkycService.Domain/Ekyc/Services/IDocumentStorageService.cs`
```csharp
using System;
using System.IO;
using System.Threading.Tasks;

namespace EkycService.Ekyc.Services;

public interface IDocumentStorageService
{
    Task<string> SaveDocumentAsync(
        Guid submissionId,
        DocumentType documentType,
        Stream fileStream,
        string fileName);

    Task<Stream> GetDocumentAsync(string filePath);

    Task DeleteDocumentAsync(string filePath);

    Task<bool> DocumentExistsAsync(string filePath);
}
```

---

### Phase 3 Details: Application Layer
(To be detailed when starting Phase 3)

### Phase 4 Details: Infrastructure Layer
(To be detailed when starting Phase 4)

### Phase 5 Details: HTTP API Layer
(To be detailed when starting Phase 5)

### Phase 6 Details: Testing & Deployment
(To be detailed when starting Phase 6)

---

## Testing Strategy

### Unit Tests
- Domain entity business logic
- Value object validation
- Repository query methods
- Application service methods
- DTO mappings

### Integration Tests
- Complete eKYC submission flow
- Document upload and retrieval
- Status transitions
- Manual review workflow
- Event publishing and handling

### Performance Tests
- Document upload performance
- Concurrent submission handling
- Database query optimization
- API response times

### Security Tests
- Authentication and authorization
- File upload validation
- SQL injection prevention
- XSS prevention

---

## Deployment Checklist

### Pre-Deployment
- [ ] All unit tests passing
- [ ] Integration tests passing
- [ ] Code review completed
- [ ] Security audit completed
- [ ] Performance benchmarks met
- [ ] Documentation updated

### Infrastructure
- [ ] PostgreSQL database created
- [ ] RabbitMQ configured
- [ ] Document storage configured
- [ ] External services configured (VNeID, OCR, Face Recognition)
- [ ] SSL certificates installed
- [ ] Monitoring configured

### Database
- [ ] Migrations applied
- [ ] Seed data loaded
- [ ] Backup strategy implemented
- [ ] Connection pooling configured

### Configuration
- [ ] Environment variables set
- [ ] Connection strings configured
- [ ] API keys secured
- [ ] Logging configured
- [ ] Health checks configured

### Post-Deployment
- [ ] Smoke tests passed
- [ ] Monitoring alerts configured
- [ ] Documentation published
- [ ] Team training completed

---

## Timeline Estimate

| Phase | Duration | Status |
|-------|----------|--------|
| Phase 1: Project Setup | 1 hour | ✅ Complete |
| Phase 2: Domain Layer | 3 hours | 🚧 Pending |
| Phase 3: Application Layer | 4 hours | 🚧 Pending |
| Phase 4: Infrastructure Layer | 4 hours | 🚧 Pending |
| Phase 5: HTTP API Layer | 3 hours | 🚧 Pending |
| Phase 6: Testing & Deployment | 3 hours | 🚧 Pending |
| **Total** | **18 hours** | **5.6% Complete** |

---

## Success Criteria

- [ ] All API endpoints functional
- [ ] eKYC submission flow working end-to-end
- [ ] Document upload and storage working
- [ ] Manual review workflow functional
- [ ] Events publishing to RabbitMQ
- [ ] >80% unit test coverage
- [ ] Integration tests passing
- [ ] Swagger documentation complete
- [ ] Performance benchmarks met
- [ ] Security audit passed

---

## References

- [SERVICE_DEVELOPMENT_GUIDE.md](../../docs/technical/SERVICE_DEVELOPMENT_GUIDE.md)
- [InvestorProfileService Implementation](../InvestorProfileService/IMPLEMENTATION_SUMMARY.md)
- [IdentityService Implementation](../IdentityService/IMPLEMENTATION_SUMMARY.md)
- [ABP Framework Documentation](https://abp.io/docs/latest)
- [EkycService README](./README.md)

---

**Document Version**: 1.0
**Last Updated**: January 11, 2026
**Author**: SFMS Development Team
**Status**: Living Document - Updated as implementation progresses
