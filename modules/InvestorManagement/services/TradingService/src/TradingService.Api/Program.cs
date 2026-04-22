using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Npgsql;
using TradingService.Api;
using TradingService.Api.Infrastructure;
using TradingService.Api.Repositories;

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
}

// API endpoints
app.MapTradingEndpoints();

// SignalR Hub endpoint
app.MapHub<TradingHub>("/hubs/trading");

app.Run();

