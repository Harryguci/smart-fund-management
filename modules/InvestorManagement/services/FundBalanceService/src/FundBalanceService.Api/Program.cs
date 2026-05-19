using System.Text.Json;
using System.Text.Json.Serialization;
using FundBalanceService.Api;
using FundBalanceService.Api.Infrastructure;
using FundBalanceService.Api.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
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

builder.Services.AddAuthorization();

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

builder.Services.Configure<CertificateLedgerOptions>(
    configuration.GetSection(CertificateLedgerOptions.SectionName));

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

// Database connection factory (PostgreSQL)
var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ =>
    () => new NpgsqlConnection(connectionString));

// EF Core DbContext
builder.Services.AddDbContext<FundBalanceDbContext>(options =>
    options.UseNpgsql(connectionString));

// Repositories
builder.Services.AddScoped<IFundReadRepository, DapperFundReadRepository>();
builder.Services.AddScoped<PaymentCreditRepository>();

// Market data integration (for NAV/valuation previews)
builder.Services.AddHttpClient<IMarketDataClient, MarketDataClient>();
builder.Services.AddHttpClient<INavTriggerService, NavTriggerService>(client =>
{
    var baseUrl = configuration.GetSection("AccountingService")["BaseUrl"] ?? "http://localhost:5201";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/'));
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<ITradingPortfolioMoneyFlowClient, TradingPortfolioMoneyFlowClient>(client =>
{
    var baseUrl = configuration.GetSection("TradingService")["BaseUrl"] ?? "http://localhost:5010";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/'));
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Event publisher (NAVCalculated)
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddSingleton<ICertificateRequestNotificationPublisher, CertificateRequestNotificationPublisher>();
builder.Services.AddSingleton<INavReportNotificationPublisher, NavReportNotificationPublisher>();
builder.Services.AddHostedService<PaymentConfirmedConsumerService>();

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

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
    Service = "FundBalanceService",
    Status = "Running"
}));

// Admin funds endpoints
app.MapAdminFundsEndpoints();
app.MapInvestorBalancesEndpoints();
app.MapNavExportEndpoints();
app.MapNavReportManagementEndpoints();
app.MapReportManagementEndpoints();
app.MapInvestorStatementEndpoints();

// Initialize core tables via raw SQL (fund_admin_summaries, fund_flows, wallet tables, etc.)
// These tables are not covered by EF Core migrations and must be created before migration runs.
var connectionFactory = app.Services.GetRequiredService<Func<NpgsqlConnection>>();
await DapperFundReadRepository.InitializeSchemaAsync(connectionFactory);

// Apply EF Core migrations (voting tables, etc.)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FundBalanceDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();
