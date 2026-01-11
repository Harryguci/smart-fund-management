# Service Development Guide - SFMS InvestorManagement Module

## Overview

This guide provides step-by-step instructions for building ABP Framework-based services within the SFMS InvestorManagement module. It is based on the successful implementation of the **InvestorProfileService** and follows SFMS architectural patterns.

**Target Audience**: Developers building new services (IdentityService, EkycService, ComplianceService, etc.)

**Last Updated**: January 11, 2026

---

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Service Architecture](#service-architecture)
3. [Step-by-Step Implementation](#step-by-step-implementation)
4. [Configuration Guide](#configuration-guide)
5. [Database Setup](#database-setup)
6. [RabbitMQ Integration](#rabbitmq-integration)
7. [Testing](#testing)
8. [Common Issues & Solutions](#common-issues--solutions)
9. [Best Practices](#best-practices)

---

## Prerequisites

### Required Tools

- **.NET SDK**: 10.0 or higher
- **ABP CLI**: 10.0.1 or higher
- **Docker Desktop**: For PostgreSQL and RabbitMQ
- **IDE**: Visual Studio 2022 / VS Code / JetBrains Rider
- **Git**: For version control

### Required Services (via Docker)

```bash
# Navigate to the module directory
cd e:\final_project\SmartFund\modules\InvestorManagement

# Start infrastructure services
docker-compose up -d postgres rabbitmq
```

### Verify Infrastructure

```bash
# PostgreSQL
docker exec -it sfms-postgres psql -U sfms -d postgres -c "SELECT version();"

# RabbitMQ Management UI
# Open browser: http://localhost:15672
# Credentials: sfms / changeme_rabbit
```

---

## Service Architecture

### ABP Framework Structure

All ABP services follow a **layered DDD architecture**:

```
YourService/
├── src/
│   ├── YourService.Domain.Shared/      # Enums, constants, shared DTOs
│   ├── YourService.Domain/             # Entities, aggregates, domain events
│   ├── YourService.Application.Contracts/ # Service interfaces, DTOs
│   ├── YourService.Application/        # Application services
│   ├── YourService.EntityFrameworkCore/ # DbContext, repositories
│   ├── YourService.HttpApi/            # REST controllers
│   ├── YourService.HttpApi.Client/     # Auto-generated HTTP clients
│   ├── YourService.Web/                # Host application
│   └── YourService.DbMigrator/         # Database seeding tool
└── test/
    ├── YourService.Domain.Tests/
    ├── YourService.Application.Tests/
    ├── YourService.EntityFrameworkCore.Tests/
    └── YourService.Web.Tests/
```

### When to Use ABP Framework

✅ **Use ABP for:**

- User-centric services (Identity, Investor, Admin)
- Services requiring audit logging
- Multi-tenant services
- CRUD-heavy services with business workflows
- Services with complex permission requirements

❌ **Use Minimal API for:**

- High-performance calculation services (NAV, Portfolio Valuation)
- Event-driven processors
- Internal gRPC-only services
- Services with minimal business logic

_Reference: [tech_stack.md](tech_stack.md)_

---

## Step-by-Step Implementation

### Step 1: Create ABP Service Project

```bash
# Navigate to services directory
cd e:\final_project\SmartFund\modules\InvestorManagement\services

# Create new ABP application (replace YourService with actual name)
abp new YourService -t app --database-provider ef --database-management-system PostgreSQL -u none --version 10.0.1

# Example for IdentityService:
abp new IdentityService -t app --database-provider ef --database-management-system PostgreSQL -u none --version 10.0.1
```

**Template Options Explained:**

- `-t app`: Application template (not module)
- `--database-provider ef`: Entity Framework Core
- `--database-management-system PostgreSQL`: PostgreSQL database
- `-u none`: No UI (API-only service)
- `--version 10.0.1`: ABP Framework version

### Step 2: Clean Up Generated Structure

ABP generates some files you may not need:

```bash
cd YourService/src

# Optional: Remove unnecessary projects if you don't need them
# Keep: Domain, Domain.Shared, Application, Application.Contracts, EntityFrameworkCore, HttpApi, Web, DbMigrator
# Can remove: HttpApi.Client (if not needed), BlazorServer/MVC UI projects
```

### Step 3: Define Domain Layer

#### 3.1 Create Enums and Constants (Domain.Shared)

**File**: `src/YourService.Domain.Shared/YourEntities/YourEntityStatus.cs`

```csharp
namespace YourService.YourEntities;

public enum YourEntityStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Inactive = 3
}
```

**File**: `src/YourService.Domain.Shared/YourEntities/YourEntityConsts.cs`

```csharp
namespace YourService.YourEntities;

public static class YourEntityConsts
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 500;
    // Add your constants here
}
```

#### 3.2 Create Value Objects (Domain)

**File**: `src/YourService.Domain/YourEntities/Address.cs`

```csharp
using Volo.Abp.Domain.Values;

namespace YourService.YourEntities;

public class Address : ValueObject
{
    public string Street { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string Province { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;

    private Address() { } // EF Core constructor

    public Address(string street, string city, string province, string postalCode, string country)
    {
        Street = street;
        City = city;
        Province = province;
        PostalCode = postalCode;
        Country = country;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Street;
        yield return City;
        yield return Province;
        yield return PostalCode;
        yield return Country;
    }
}
```

#### 3.3 Create Entities (Domain)

**File**: `src/YourService.Domain/YourEntities/YourEntity.cs`

```csharp
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace YourService.YourEntities;

public class YourEntity : FullAuditedAggregateRoot<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public YourEntityStatus Status { get; private set; }

    // Private constructor for EF Core
    private YourEntity() { }

    // Public constructor for creating new entities
    public YourEntity(
        Guid id,
        string name,
        string description) : base(id)
    {
        SetName(name);
        SetDescription(description);
        Status = YourEntityStatus.Pending;
    }

    // Business methods
    public void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), YourEntityConsts.MaxNameLength);
    }

    public void SetDescription(string description)
    {
        Description = Check.Length(description, nameof(description), YourEntityConsts.MaxDescriptionLength);
    }

    public void Activate()
    {
        Status = YourEntityStatus.Active;
    }

    public void Suspend()
    {
        Status = YourEntityStatus.Suspended;
    }

    public void Deactivate()
    {
        Status = YourEntityStatus.Inactive;
    }
}
```

#### 3.4 Create Repository Interface (Domain)

**File**: `src/YourService.Domain/YourEntities/IYourEntityRepository.cs`

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace YourService.YourEntities;

public interface IYourEntityRepository : IRepository<YourEntity, Guid>
{
    Task<YourEntity?> FindByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<bool> IsNameUniqueAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
}
```

#### 3.5 Create Domain Events (Domain)

**File**: `src/YourService.Domain/YourEntities/Events/YourEntityStatusChangedEvent.cs`

```csharp
using System;

namespace YourService.YourEntities.Events;

[Serializable]
public class YourEntityStatusChangedEvent
{
    public Guid EntityId { get; set; }
    public YourEntityStatus OldStatus { get; set; }
    public YourEntityStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }

    public YourEntityStatusChangedEvent(Guid entityId, YourEntityStatus oldStatus, YourEntityStatus newStatus)
    {
        EntityId = entityId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        ChangedAt = DateTime.UtcNow;
    }
}
```

### Step 4: Define Application Layer

#### 4.1 Create DTOs (Application.Contracts)

**File**: `src/YourService.Application.Contracts/YourEntities/YourEntityDto.cs`

```csharp
using System;
using Volo.Abp.Application.Dtos;

namespace YourService.YourEntities;

public class YourEntityDto : FullAuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public YourEntityStatus Status { get; set; }
}
```

**File**: `src/YourService.Application.Contracts/YourEntities/CreateYourEntityDto.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace YourService.YourEntities;

public class CreateYourEntityDto
{
    [Required]
    [StringLength(YourEntityConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(YourEntityConsts.MaxDescriptionLength)]
    public string Description { get; set; } = string.Empty;
}
```

**File**: `src/YourService.Application.Contracts/YourEntities/UpdateYourEntityDto.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace YourService.YourEntities;

public class UpdateYourEntityDto
{
    [Required]
    [StringLength(YourEntityConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(YourEntityConsts.MaxDescriptionLength)]
    public string Description { get; set; } = string.Empty;
}
```

#### 4.2 Create Application Service Interface (Application.Contracts)

**File**: `src/YourService.Application.Contracts/YourEntities/IYourEntityAppService.cs`

```csharp
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace YourService.YourEntities;

public interface IYourEntityAppService : IApplicationService
{
    Task<YourEntityDto> GetAsync(Guid id);
    Task<PagedResultDto<YourEntityDto>> GetListAsync(PagedAndSortedResultRequestDto input);
    Task<YourEntityDto> CreateAsync(CreateYourEntityDto input);
    Task<YourEntityDto> UpdateAsync(Guid id, UpdateYourEntityDto input);
    Task DeleteAsync(Guid id);
    Task<YourEntityDto> ActivateAsync(Guid id);
    Task<YourEntityDto> SuspendAsync(Guid id);
    Task<YourEntityDto> DeactivateAsync(Guid id);
}
```

#### 4.3 Create Application Service Implementation (Application)

**File**: `src/YourService.Application/YourEntities/YourEntityAppService.cs`

```csharp
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;

namespace YourService.YourEntities;

public class YourEntityAppService : ApplicationService, IYourEntityAppService
{
    private readonly IYourEntityRepository _repository;
    private readonly IDistributedEventBus _distributedEventBus;

    public YourEntityAppService(
        IYourEntityRepository repository,
        IDistributedEventBus distributedEventBus)
    {
        _repository = repository;
        _distributedEventBus = distributedEventBus;
    }

    public async Task<YourEntityDto> GetAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }

    public async Task<PagedResultDto<YourEntityDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        var totalCount = await _repository.GetCountAsync();
        var items = await _repository.GetPagedListAsync(
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting ?? "Name"
        );

        return new PagedResultDto<YourEntityDto>(
            totalCount,
            ObjectMapper.Map<List<YourEntity>, List<YourEntityDto>>(items)
        );
    }

    public async Task<YourEntityDto> CreateAsync(CreateYourEntityDto input)
    {
        // Check uniqueness
        if (!await _repository.IsNameUniqueAsync(input.Name))
        {
            throw new UserFriendlyException($"Name '{input.Name}' already exists.");
        }

        var entity = new YourEntity(
            GuidGenerator.Create(),
            input.Name,
            input.Description
        );

        await _repository.InsertAsync(entity, autoSave: true);

        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }

    public async Task<YourEntityDto> UpdateAsync(Guid id, UpdateYourEntityDto input)
    {
        var entity = await _repository.GetAsync(id);

        // Check uniqueness if name changed
        if (entity.Name != input.Name && !await _repository.IsNameUniqueAsync(input.Name, id))
        {
            throw new UserFriendlyException($"Name '{input.Name}' already exists.");
        }

        entity.SetName(input.Name);
        entity.SetDescription(input.Description);

        await _repository.UpdateAsync(entity, autoSave: true);

        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    public async Task<YourEntityDto> ActivateAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        var oldStatus = entity.Status;

        entity.Activate();
        await _repository.UpdateAsync(entity, autoSave: true);

        // Publish domain event
        await _distributedEventBus.PublishAsync(
            new YourEntityStatusChangedEvent(id, oldStatus, entity.Status)
        );

        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }

    public async Task<YourEntityDto> SuspendAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        var oldStatus = entity.Status;

        entity.Suspend();
        await _repository.UpdateAsync(entity, autoSave: true);

        await _distributedEventBus.PublishAsync(
            new YourEntityStatusChangedEvent(id, oldStatus, entity.Status)
        );

        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }

    public async Task<YourEntityDto> DeactivateAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        var oldStatus = entity.Status;

        entity.Deactivate();
        await _repository.UpdateAsync(entity, autoSave: true);

        await _distributedEventBus.PublishAsync(
            new YourEntityStatusChangedEvent(id, oldStatus, entity.Status)
        );

        return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
    }
}
```

#### 4.4 Configure AutoMapper (Application)

**File**: `src/YourService.Application/YourServiceApplicationAutoMapperProfile.cs`

```csharp
using AutoMapper;
using YourService.YourEntities;

namespace YourService;

public class YourServiceApplicationAutoMapperProfile : Profile
{
    public YourServiceApplicationAutoMapperProfile()
    {
        // Entity to DTO mappings
        CreateMap<YourEntity, YourEntityDto>();

        // Add other mappings as needed
    }
}
```

### Step 5: Define Data Access Layer

#### 5.1 Create DbContext (EntityFrameworkCore)

**File**: `src/YourService.EntityFrameworkCore/EntityFrameworkCore/YourServiceDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using YourService.YourEntities;

namespace YourService.EntityFrameworkCore;

[ConnectionStringName("Default")]
public class YourServiceDbContext : AbpDbContext<YourServiceDbContext>
{
    public DbSet<YourEntity> YourEntities { get; set; } = null!;

    public YourServiceDbContext(DbContextOptions<YourServiceDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureYourService();
    }
}
```

#### 5.2 Configure Entity Mappings (EntityFrameworkCore)

**File**: `src/YourService.EntityFrameworkCore/EntityFrameworkCore/YourServiceDbContextModelCreatingExtensions.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;
using YourService.YourEntities;

namespace YourService.EntityFrameworkCore;

public static class YourServiceDbContextModelCreatingExtensions
{
    public static void ConfigureYourService(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<YourEntity>(b =>
        {
            b.ToTable("AppYourEntities");

            b.ConfigureByConvention(); // Auto-configure CreationTime, etc.

            // Properties
            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(YourEntityConsts.MaxNameLength);

            b.Property(x => x.Description)
                .HasMaxLength(YourEntityConsts.MaxDescriptionLength);

            b.Property(x => x.Status)
                .IsRequired();

            // Indexes
            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.Status);
        });
    }
}
```

#### 5.3 Implement Repository (EntityFrameworkCore)

**File**: `src/YourService.EntityFrameworkCore/YourEntities/EfCoreYourEntityRepository.cs`

```csharp
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using YourService.EntityFrameworkCore;

namespace YourService.YourEntities;

public class EfCoreYourEntityRepository :
    EfCoreRepository<YourServiceDbContext, YourEntity, Guid>,
    IYourEntityRepository
{
    public EfCoreYourEntityRepository(
        IDbContextProvider<YourServiceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<YourEntity?> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet.FirstOrDefaultAsync(x => x.Name == name, cancellationToken);
    }

    public async Task<bool> IsNameUniqueAsync(
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = dbSet.Where(x => x.Name == name);

        if (excludeId.HasValue)
        {
            query = query.Where(x => x.Id != excludeId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }
}
```

### Step 6: Define HTTP API Layer

**File**: `src/YourService.HttpApi/YourEntities/YourEntityController.cs`

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace YourService.YourEntities;

[Area(YourServiceRemoteServiceConsts.ModuleName)]
[RemoteService(Name = YourServiceRemoteServiceConsts.RemoteServiceName)]
[Route("api/your-entities")]
public class YourEntityController : AbpControllerBase, IYourEntityAppService
{
    private readonly IYourEntityAppService _service;

    public YourEntityController(IYourEntityAppService service)
    {
        _service = service;
    }

    [HttpGet("{id}")]
    public Task<YourEntityDto> GetAsync(Guid id)
    {
        return _service.GetAsync(id);
    }

    [HttpGet]
    public Task<PagedResultDto<YourEntityDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        return _service.GetListAsync(input);
    }

    [HttpPost]
    public Task<YourEntityDto> CreateAsync(CreateYourEntityDto input)
    {
        return _service.CreateAsync(input);
    }

    [HttpPut("{id}")]
    public Task<YourEntityDto> UpdateAsync(Guid id, UpdateYourEntityDto input)
    {
        return _service.UpdateAsync(id, input);
    }

    [HttpDelete("{id}")]
    public Task DeleteAsync(Guid id)
    {
        return _service.DeleteAsync(id);
    }

    [HttpPatch("{id}/activate")]
    public Task<YourEntityDto> ActivateAsync(Guid id)
    {
        return _service.ActivateAsync(id);
    }

    [HttpPatch("{id}/suspend")]
    public Task<YourEntityDto> SuspendAsync(Guid id)
    {
        return _service.SuspendAsync(id);
    }

    [HttpPatch("{id}/deactivate")]
    public Task<YourEntityDto> DeactivateAsync(Guid id)
    {
        return _service.DeactivateAsync(id);
    }
}
```

---

## Configuration Guide

### appsettings.json (Web Project)

**File**: `src/YourService.Web/appsettings.json`

```json
{
  "App": {
    "SelfUrl": "https://localhost:44XXX",
    "HealthCheckUrl": "/health-status"
  },
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=sfms_your_service;User ID=sfms;Password=changeme_postgres;"
  },
  "AuthServer": {
    "Authority": "https://localhost:44XXX",
    "RequireHttpsMetadata": true,
    "CertificatePassPhrase": "your-passphrase-here"
  },
  "StringEncryption": {
    "DefaultPassPhrase": "your-encryption-passphrase"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost",
        "Port": "5672",
        "UserName": "sfms",
        "Password": "changeme_rabbit",
        "VirtualHost": "sfms"
      }
    },
    "EventBus": {
      "ClientName": "YourService",
      "ExchangeName": "SFMS.InvestorManagement"
    }
  }
}
```

### appsettings.json (DbMigrator Project)

**File**: `src/YourService.DbMigrator/appsettings.json`

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=sfms_your_service;User ID=sfms;Password=changeme_postgres;"
  },
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost",
        "Port": "5672",
        "UserName": "sfms",
        "Password": "changeme_rabbit",
        "VirtualHost": "sfms"
      }
    },
    "EventBus": {
      "ClientName": "YourService_DbMigrator",
      "ExchangeName": "SFMS.InvestorManagement"
    }
  }
}
```

### Module Configuration

**File**: `src/YourService.EntityFrameworkCore/EntityFrameworkCore/YourServiceEntityFrameworkCoreModule.cs`

Add RabbitMQ dependency:

```csharp
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.Modularity;

[DependsOn(
    typeof(YourServiceDomainModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpEventBusRabbitMqModule)  // Add this
)]
public class YourServiceEntityFrameworkCoreModule : AbpModule
{
    // Configuration here
}
```

---

## Database Setup

### Step 1: Create Database Migration

```bash
cd e:\final_project\SmartFund\modules\InvestorManagement\services\YourService\src
cd src\YourService.EntityFrameworkCore

# Create initial migration
dotnet ef migrations add InitialCreate --startup-project ../YourService.Web
```

### Step 2: Apply Migration

**Option A: Using EF Core CLI**

```bash
dotnet ef database update --startup-project ../YourService.Web
```

**Option B: Using DbMigrator (Recommended)**

```bash
cd ../YourService.DbMigrator
dotnet run
```

### Step 3: Verify Database

```sql
-- Connect to PostgreSQL
docker exec -it sfms-postgres psql -U sfms -d sfms_your_service

-- List tables
\dt

-- Check your entity table
SELECT * FROM "AppYourEntities";
```

---

## RabbitMQ Integration

### Critical Configuration

**IMPORTANT**: The `VirtualHost` setting is required to match Docker configuration.

#### Docker Compose Configuration

Check your [docker-compose.yml](../../docker-compose.yml):

```yaml
rabbitmq:
  environment:
    RABBITMQ_DEFAULT_VHOST: sfms # This must match your config
```

#### Application Configuration

**Both Web and DbMigrator must include:**

```json
{
  "RabbitMQ": {
    "Connections": {
      "Default": {
        "HostName": "localhost",
        "Port": "5672",
        "UserName": "sfms",
        "Password": "changeme_rabbit",
        "VirtualHost": "sfms"    ← CRITICAL: Must match Docker config
      }
    }
  }
}
```

### Common RabbitMQ Errors

#### Error: `ACCESS_REFUSED - Login was refused`

**Solution**: Check username/password in appsettings.json matches Docker configuration.

#### Error: `NOT_ALLOWED - vhost / not found`

**Solution**: Add `"VirtualHost": "sfms"` to RabbitMQ configuration.

#### Error: `None of the specified endpoints were reachable`

**Solution**: Ensure RabbitMQ Docker container is running:

```bash
docker ps | grep rabbitmq
# If not running:
docker-compose up -d rabbitmq
```

### Verify RabbitMQ Connection

1. Access RabbitMQ Management UI: http://localhost:15672
2. Login: `sfms` / `changeme_rabbit`
3. Check **Connections** tab for your service
4. Check **Exchanges** for `SFMS.InvestorManagement`

---

## Testing

### Build the Service

```bash
cd e:\final_project\SmartFund\modules\InvestorManagement\services\YourService\src

# Build all projects
dotnet build

# Check for errors
# Fix any compilation issues before proceeding
```

### Run Database Migrator

```bash
cd src\YourService.DbMigrator
dotnet run
```

**Expected Output:**

```
[INF] Started database migrations...
[INF] Migrating schema for host database...
[INF] Executing host database seed...
[INF] Successfully completed migrations.
```

### Run the Service

```bash
cd ../YourService.Web
dotnet run
```

**Expected Output:**

```
Now listening on: https://localhost:44XXX
Now listening on: http://localhost:5XXX
```

### Test API with Swagger

1. Open browser: `https://localhost:44XXX/swagger`
2. Test endpoints:
   - POST `/api/your-entities` - Create entity
   - GET `/api/your-entities` - List entities
   - GET `/api/your-entities/{id}` - Get entity
   - PUT `/api/your-entities/{id}` - Update entity
   - PATCH `/api/your-entities/{id}/activate` - Activate
   - DELETE `/api/your-entities/{id}` - Delete

### Unit Testing

```bash
cd ../../test/YourService.Domain.Tests
dotnet test

cd ../YourService.Application.Tests
dotnet test
```

---

## Common Issues & Solutions

### Issue: Build Errors

**Error**: `The type or namespace name 'YourEntity' could not be found`

**Solution**:

1. Check project references in `.csproj` files
2. Ensure correct namespaces in `using` statements
3. Rebuild solution: `dotnet build`

---

### Issue: DbContext Not Found

**Error**: `No database provider has been configured for this DbContext`

**Solution**: Check `YourServiceEntityFrameworkCoreModule.cs`:

```csharp
public override void ConfigureServices(ServiceConfigurationContext context)
{
    context.Services.AddAbpDbContext<YourServiceDbContext>(options =>
    {
        options.AddDefaultRepositories(includeAllEntities: true);
    });

    Configure<AbpDbContextOptions>(options =>
    {
        options.UseNpgsql();  // Ensure this is configured
    });
}
```

---

### Issue: Migration Fails

**Error**: `Unable to create an object of type 'YourServiceDbContext'`

**Solution**: Ensure connection string is set in Web project's `appsettings.json`.

---

### Issue: AutoMapper Configuration Missing

**Error**: `Missing type map configuration or unsupported mapping`

**Solution**: Add mapping in `YourServiceApplicationAutoMapperProfile.cs`:

```csharp
CreateMap<YourEntity, YourEntityDto>();
```

---

## Best Practices

### 1. Domain-Driven Design

✅ **Do:**

- Keep business logic in domain entities
- Use value objects for composite values
- Use domain events for cross-aggregate communication
- Implement repository interfaces in Domain layer

❌ **Don't:**

- Put business logic in application services
- Directly expose entities in API
- Use domain entities as DTOs

### 2. Naming Conventions

**Entities**: `PascalCase`, singular (e.g., `Investor`, `BankAccount`)

**DTOs**: Entity name + suffix (e.g., `InvestorDto`, `CreateInvestorDto`)

**Services**: Entity name + `AppService` (e.g., `InvestorAppService`)

**Repositories**: `EfCore` + Entity name + `Repository` (e.g., `EfCoreInvestorRepository`)

**Controllers**: Entity name + `Controller` (e.g., `InvestorController`)

### 3. Error Handling

Use ABP's `UserFriendlyException` for business rule violations:

```csharp
if (!await _repository.IsNameUniqueAsync(input.Name))
{
    throw new UserFriendlyException($"Name '{input.Name}' already exists.");
}
```

### 4. Validation

Use Data Annotations in DTOs:

```csharp
[Required]
[StringLength(YourEntityConsts.MaxNameLength)]
public string Name { get; set; } = string.Empty;

[EmailAddress]
public string Email { get; set; } = string.Empty;
```

### 5. Async/Await

Always use async methods for I/O operations:

```csharp
// ✅ Good
public async Task<YourEntityDto> GetAsync(Guid id)
{
    var entity = await _repository.GetAsync(id);
    return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
}

// ❌ Bad
public YourEntityDto Get(Guid id)
{
    var entity = _repository.GetAsync(id).Result;  // Blocking!
    return ObjectMapper.Map<YourEntity, YourEntityDto>(entity);
}
```

### 6. Database Indexes

Add indexes for frequently queried fields:

```csharp
builder.Entity<YourEntity>(b =>
{
    b.HasIndex(x => x.Name);
    b.HasIndex(x => x.Status);
    b.HasIndex(x => x.Email).IsUnique();
});
```

### 7. Soft Delete

ABP provides soft delete automatically when using `FullAuditedAggregateRoot`:

```csharp
public class YourEntity : FullAuditedAggregateRoot<Guid>
{
    // IsDeleted, DeleterId, DeletionTime are auto-added
}
```

### 8. Connection Strings

Use consistent database naming:

```
Pattern: sfms_{service_name}

Examples:
- sfms_investor_profile
- sfms_identity
- sfms_ekyc
- sfms_compliance
```

### 9. RabbitMQ Exchange Naming

Use module-level exchanges:

```
Pattern: SFMS.{ModuleName}

Examples:
- SFMS.InvestorManagement
- SFMS.FundManagement
- SFMS.Compliance
```

### 10. Port Allocation

Use consistent port ranges:

```
Pattern: 443XX (HTTPS), 50XX (HTTP)

Examples:
- InvestorProfileService: 44366, 5128
- IdentityService: 44367, 5129
- EkycService: 44368, 5130
```

---

## Reference Implementation

For a complete working example, see:

- [InvestorProfileService Implementation](../../services/InvestorProfileService/IMPLEMENTATION_SUMMARY.md)
- [InvestorProfileService Source Code](../../services/InvestorProfileService/src)

---

## Next Steps After Implementation

### 1. Add Integration Tests

- Test API endpoints
- Test repository operations
- Test event publishing

### 2. Add gRPC Endpoints

- Define proto contracts
- Implement gRPC services
- Configure service discovery

### 3. Configure Authentication

- Integrate with Identity Service
- Add JWT validation
- Configure permissions

### 4. Add Observability

- Configure Serilog
- Add OpenTelemetry
- Set up health checks

### 5. Documentation

- Generate API documentation
- Write developer guide
- Create deployment guide

---

## Support & Resources

### Official Documentation

- [ABP Framework Docs](https://abp.io/docs/latest)
- [Entity Framework Core Docs](https://learn.microsoft.com/en-us/ef/core/)
- [PostgreSQL Docs](https://www.postgresql.org/docs/)
- [RabbitMQ Docs](https://www.rabbitmq.com/documentation.html)

### SFMS Documentation

- [Architecture Overview](../../services/ARCHITECTURE.md)
- [Tech Stack Guide](tech_stack.md)
- [Phase 1 Plan](phase1.md)

### Getting Help

- Check existing services for examples
- Review ABP Framework samples
- Consult with team leads

---

**Last Updated**: January 11, 2026
**Version**: 1.0
**Author**: SFMS Development Team
