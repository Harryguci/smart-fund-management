using MarketDataService.Api;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using MarketDataService.Api.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using StackExchange.Redis;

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

// Database connection factory (PostgreSQL)
var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ => () => new NpgsqlConnection(connectionString));

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var redis = configuration.GetSection("Redis")["ConnectionString"] ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(redis);
});

// Repositories & cache
builder.Services.AddScoped<IQuoteRepository, DapperQuoteRepository>();
builder.Services.AddScoped<ISymbolRepository, DapperSymbolRepository>();
builder.Services.AddScoped<IAlertRepository, DapperAlertRepository>();
builder.Services.AddSingleton<IQuoteCache, RedisQuoteCache>();

// RabbitMQ publisher
builder.Services.AddSingleton<RabbitMqPublisher>();

// Simple polling stats for diagnostics
builder.Services.AddSingleton<PollingStatus>();

// Providers
builder.Services.AddHttpClient<RestJsonQuoteProvider>();
builder.Services.AddSingleton<IStockQuoteProvider>(sp =>
{
    var opts = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
    return string.Equals(opts.Mode, "Rest", StringComparison.OrdinalIgnoreCase)
        || string.Equals(opts.Mode, "RestJson", StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<RestJsonQuoteProvider>()
        : new MockQuoteProvider();
});

// Background workers
builder.Services.AddHostedService<MarketDataPollingWorker>();

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Health endpoints used by gateway active checks
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));

// Basic root endpoint
app.MapGet("/", () => Results.Ok(new
{
    Service = "MarketDataService",
    Status = "Running"
}));

// Initialize database objects and seed symbols
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<Func<NpgsqlConnection>>();
    await using var conn = factory();
    await conn.OpenAsync();
    await DatabaseInitializer.EnsureCreatedAsync(conn, CancellationToken.None);

    var symbolRepo = scope.ServiceProvider.GetRequiredService<ISymbolRepository>();
    var marketOpts = configuration.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
    await SymbolSeeder.SeedIfEmptyAsync(symbolRepo, marketOpts.Symbols, CancellationToken.None);
}

// API endpoints
app.MapMarketDataEndpoints();

app.Run();

