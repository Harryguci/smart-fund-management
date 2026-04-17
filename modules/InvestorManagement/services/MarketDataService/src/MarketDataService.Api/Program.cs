using MarketDataService.Api;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using MarketDataService.Api.Realtime;
using MarketDataService.Api.Services;
using MarketDataService.Api.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using RabbitMQ.Client;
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
        
        // Configure SignalR to accept access_token query parameter
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/realtime"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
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

// Options (also used by hosted workers via IOptionsMonitor)
builder.Services.Configure<MarketDataOptions>(configuration.GetSection("MarketData"));
builder.Services.Configure<EodDataOptions>(configuration.GetSection("EodData"));

// Repositories & cache
builder.Services.AddScoped<IQuoteRepository, DapperQuoteRepository>();
builder.Services.AddScoped<ISymbolRepository, DapperSymbolRepository>();
builder.Services.AddScoped<IAlertRepository, DapperAlertRepository>();
builder.Services.AddScoped<IPriceOverrideRepository, DapperPriceOverrideRepository>();
builder.Services.AddScoped<IEodBarRepository, DapperEodBarRepository>();
builder.Services.AddSingleton<IQuoteCache, RedisQuoteCache>();

// RabbitMQ publisher
builder.Services.AddSingleton<RabbitMqPublisher>();

// RabbitMQ ConnectionFactory for consumer
builder.Services.AddSingleton<ConnectionFactory>(sp =>
{
    var rabbitSection = configuration.GetSection("RabbitMQ");
    return new ConnectionFactory
    {
        HostName = rabbitSection["Host"] ?? "localhost",
        Port = rabbitSection.GetValue<int?>("Port") ?? 5672,
        VirtualHost = rabbitSection["VirtualHost"] ?? "/",
        UserName = rabbitSection["Username"] ?? "guest",
        Password = rabbitSection["Password"] ?? "guest",
        DispatchConsumersAsync = true
    };
});

// Simple polling stats for diagnostics
builder.Services.AddSingleton<PollingStatus>();

// Realtime services
builder.Services.AddMarketDataRealtime();

// Add controllers for SSE endpoint
builder.Services.AddControllers();

// Configure SignalR to use JWT tokens
builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/realtime"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// Providers
builder.Services.AddHttpClient<RestJsonQuoteProvider>();
builder.Services.AddHttpClient<IAlphaVantageApiClient, AlphaVantageApiClient>();
builder.Services.AddHttpClient<IMassiveApiClient, MassiveApiClient>();

var eodReqTimeout = configuration.GetSection("EodData").GetValue<int?>("RequestTimeoutSeconds") ?? 60;
builder.Services.AddHttpClient<EodDataSoapClient>(http =>
{
    http.Timeout = TimeSpan.FromSeconds(Math.Clamp(eodReqTimeout, 10, 600));
});
builder.Services.AddScoped<IEodHistoricalSyncService, EodHistoricalSyncService>();
builder.Services.AddSingleton<IAlphaVantageGlobalQuoteAdapter, AlphaVantageGlobalQuoteAdapter>();
builder.Services.AddSingleton<IAlphaVantageBulkQuotesAdapter, AlphaVantageBulkQuotesAdapter>();
builder.Services.AddTransient<AlphaVantageQuoteProvider>();
builder.Services.AddSingleton<IMassiveSnapshotAdapter, MassiveSnapshotAdapter>();
builder.Services.AddSingleton<IMassiveLastTradeAdapter, MassiveLastTradeAdapter>();
builder.Services.AddSingleton<IMassiveLastQuoteAdapter, MassiveLastQuoteAdapter>();
builder.Services.AddTransient<MassiveQuoteProvider>();
builder.Services.AddSingleton<IStockQuoteProvider>(sp =>
{
    var opts = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
    if (string.Equals(opts.Mode, "Massive", StringComparison.OrdinalIgnoreCase))
    {
        return sp.GetRequiredService<MassiveQuoteProvider>();
    }

    if (string.Equals(opts.Mode, "AlphaVantage", StringComparison.OrdinalIgnoreCase))
    {
        return sp.GetRequiredService<AlphaVantageQuoteProvider>();
    }

    if (string.Equals(opts.Mode, "Rest", StringComparison.OrdinalIgnoreCase)
        || string.Equals(opts.Mode, "RestJson", StringComparison.OrdinalIgnoreCase))
    {
        return sp.GetRequiredService<RestJsonQuoteProvider>();
    }

    return new MockQuoteProvider();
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
app.MapEodDataEndpoints();

// Realtime endpoints
app.MapMarketDataRealtimeHubs();

// Map controllers
app.MapControllers();

app.Run();

