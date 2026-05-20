using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using PaymentService.Api.Auth;
using PaymentService.Api.Infrastructure;
using PaymentService.Api.Providers.PayOS;
using PaymentService.Api.Services;
using SmartFund.Audit.Ingest;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

// Authentication & Authorization
var authSettings = configuration.GetSection("Authentication:JwtBearer");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authSettings["Authority"];
        options.Audience = authSettings["Audience"];
        options.RequireHttpsMetadata = authSettings.GetValue<bool?>("RequireHttpsMetadata") ?? false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = authSettings.GetValue<bool?>("ValidateIssuer") ?? false,
            ValidateAudience = authSettings.GetValue<bool?>("ValidateAudience") ?? false,
            ValidateLifetime = authSettings.GetValue<bool?>("ValidateLifetime") ?? true
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SpecialistOnly", policy =>
        policy.RequireRole(PaymentAuthRoles.FinanceStaffRoles));
});

var corsOrigins = configuration["App:CorsOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Where(static origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray() ?? [];

if (corsOrigins.Length == 0)
{
    corsOrigins =
    [
        "http://152.42.254.211:3000",
        "https://152.42.254.211:3000",
        "http://localhost:3000",
        "https://localhost:3000",
        "http://localhost:3001",
        "https://localhost:3001"
    ];
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(corsOrigins)
            .SetIsOriginAllowedToAllowWildcardSubdomains()
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Database connection factory (PostgreSQL)
var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ =>
    () => new NpgsqlConnection(connectionString));

// EF Core context for migrations
builder.Services.AddDbContext<PaymentService.Api.Data.PaymentDbContext>(options =>
    options.UseNpgsql(connectionString));

// Health checks
builder.Services.AddHealthChecks();

// JSON Configuration for Minimal APIs
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.Configure<PayOsOptions>(configuration.GetSection(PayOsOptions.SectionName));
builder.Services.Configure<InvestorProfileOptions>(configuration.GetSection(InvestorProfileOptions.SectionName));
builder.Services.AddHostedService<PayOsWebhookRegistrationHostedService>();

builder.Services.AddHttpClient<IInvestorProfileValidator, InvestorProfileValidator>();

var useMocks = configuration.GetValue<bool>("PaymentProviders:UseMocks");

// Payment Services DI
builder.Services.AddScoped<PaymentService.Api.Repositories.IPaymentTransactionRepository, PaymentService.Api.Repositories.PaymentTransactionRepository>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.Stripe.StripePaymentGateway>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.BankTransfer.BankTransferGateway>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.PayOS.PayOsGateway>();

if (useMocks)
{
    builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.VNPay.VNPayGateway>();
    builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.Momo.MomoGateway>();
}

builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGatewayFactory, PaymentService.Api.Providers.PaymentGatewayFactory>();
builder.Services.AddAuditIngest(configuration);
builder.Services.AddSingleton<IPaymentAuditRecorder, PaymentAuditRecorder>();
builder.Services.AddScoped<PaymentService.Api.Services.IPaymentIntegrationService, PaymentService.Api.Services.PaymentIntegrationService>();
builder.Services.AddSingleton<PaymentService.Api.Infrastructure.RabbitMqPublisher>();

var app = builder.Build();

// Apply EF Core migrations before any raw SQL touches the table.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentService.Api.Data.PaymentDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Backward-compatible schema patch for columns introduced outside EF snapshots.
await using (var connection = new NpgsqlConnection(connectionString))
{
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = """
        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "ReviewedBy" uuid NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "ReviewedAt" timestamp with time zone NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "ReviewNote" character varying(1000) NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "EvidenceReference" character varying(255) NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "PayOsOrderCode" bigint NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "TransferReference" character varying(50) NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "DepositFlow" character varying(20) NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "RequiresManualReview" boolean NOT NULL DEFAULT FALSE;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "WebhookReceivedAt" timestamp with time zone NULL;

        ALTER TABLE IF EXISTS "PaymentTransactions"
        ADD COLUMN IF NOT EXISTS "ProviderRawStatus" character varying(100) NULL;

        CREATE UNIQUE INDEX IF NOT EXISTS "IX_PaymentTransactions_PayOsOrderCode"
        ON "PaymentTransactions" ("PayOsOrderCode")
        WHERE "PayOsOrderCode" IS NOT NULL;
        """;
    await command.ExecuteNonQueryAsync();
}

app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Health endpoints used by gateway active checks
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));

// Basic root endpoint
app.MapGet("/", () => Results.Ok(new
{
    Service = "PaymentService",
    Status = "Running"
}));

// Map API Endpoints
PaymentService.Api.Endpoints.PaymentEndpoints.MapPaymentEndpoints(app);

app.Run();
