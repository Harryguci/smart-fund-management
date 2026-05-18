using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using System.Data;
using Dapper;
using Npgsql;
using TradingService.Api;
using TradingService.Api.Infrastructure;
using TradingService.Api.Repositories;
using System.Linq;

SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
SqlMapper.AddTypeMap(typeof(DateOnly), DbType.Date);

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

builder.Services.AddAuthorization(options => options.AddTradingPolicies());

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

// SignalR for real-time notifications
builder.Services.AddSignalR();

// Respect proxy headers (ApiGateway/YARP)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                               | ForwardedHeaders.XForwardedHost
                               | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Database connection factory (PostgreSQL)
var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ => () => new NpgsqlConnection(connectionString));

// EF Core (migrations / schema management)
builder.Services.AddDbContext<TradingDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "trading")));

// Repositories
builder.Services.AddScoped<ITradingRepository, DapperTradingRepository>();
builder.Services.AddScoped<CertificateRepository>();

// Tax lot selection service for Phase 3.3 liquidation management
builder.Services.AddScoped<TaxLotSelectionService>();

// Phase 3: Rebalancing Engine services
builder.Services.AddScoped<RebalancingEngine>();
builder.Services.Configure<RebalanceSchedulerOptions>(configuration.GetSection(RebalanceSchedulerOptions.SectionName));
builder.Services.AddHostedService<RebalanceSchedulerService>();

// Phase 4: Stop Order Evaluation & Settlement Monitoring background services
builder.Services.AddHostedService<StopOrderEvaluationService>();
builder.Services.AddHostedService<SettlementMonitoringService>();

// Market data integration (for portfolio valuation previews)
builder.Services.AddHttpClient<IMarketDataClient, MarketDataClient>();

// Compliance service integration (for pre-trade validation)
builder.Services.AddHttpClient<IComplianceClient, ComplianceClient>();

// RabbitMQ publisher
builder.Services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMQ"));
builder.Services.AddSingleton<RabbitMqPublisher>();

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseForwardedHeaders();

// Avoid redirecting browser to service URL in dev when behind gateway.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Health endpoints used by gateway active checks
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));

// Basic root endpoint
app.MapGet("/", () => Results.Ok(new
{
    Service = "TradingService",
    Status = "Running"
}));

// Initialize database objects
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
    await db.Database.MigrateAsync();

    var connFactory = scope.ServiceProvider.GetRequiredService<Func<NpgsqlConnection>>();
    await using var conn = connFactory();
    await conn.OpenAsync(CancellationToken.None);
    await DatabaseInitializer.EnsureCreatedAsync(conn, CancellationToken.None);
}

// Auto-seed trading.portfolios for funds that exist in fund_balance.fund_admin_summaries
// (gracefully handles case when fund_balance schema hasn't been initialized yet)
using (var scope = app.Services.CreateScope())
{
    try
    {
        var connFactory = scope.ServiceProvider.GetRequiredService<Func<NpgsqlConnection>>();
        await using var conn = connFactory();
        await conn.OpenAsync(CancellationToken.None);
        const string seedPortfoliosSql = """
            insert into trading.portfolios (portfolio_id, fund_id, name, base_currency, status, created_at, updated_at)
            select
                gen_random_uuid(),
                s.fund_id,
                s.name,
                s.currency,
                'Active',
                now(),
                now()
            from fund_balance.fund_admin_summaries s
            where not exists (
                select 1 from trading.portfolios p
                where p.fund_id = s.fund_id
            )
            on conflict do nothing;
            """;
        var seeded = await conn.ExecuteAsync(new CommandDefinition(seedPortfoliosSql, cancellationToken: CancellationToken.None));
        if (seeded > 0)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogInformation("Auto-seeded {Count} portfolio(s) from existing funds", seeded);
        }
    }
    catch (PostgresException ex) when (ex.SqlState == "42P01")
    {
        // fund_balance schema not yet initialized — skip portfolio seeding
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning("Fund balance schema not available yet, skipping portfolio auto-seed: {Message}", ex.Message);
    }
}

// API endpoints
app.MapTradingEndpoints();
app.MapCertificateSettlementEndpoints();
app.MapPortfolioReportEndpoints();

// SignalR Hub endpoint
app.MapHub<TradingHub>("/hubs/trading");

app.Run();

