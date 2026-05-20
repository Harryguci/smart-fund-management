using ComplianceService.Api;
using ComplianceService.Api.Consumers;
using ComplianceService.Api.Infrastructure;
using MassTransit;
using SmartFund.Audit.Ingest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

// Add services to the container.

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

// Database connection factory (PostgreSQL)
var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ =>
    () => new NpgsqlConnection(connectionString));

builder.Services.AddAuditIngest(configuration);
builder.Services.AddSingleton<IComplianceAuditRecorder, ComplianceAuditRecorder>();
builder.Services.Configure<ComplianceOptions>(configuration.GetSection(ComplianceOptions.SectionName));

// Repositories
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddSingleton<IComplianceNotificationPublisher, ComplianceNotificationPublisher>();
builder.Services.AddScoped<IComplianceBreachRepository, DapperComplianceBreachRepository>();
builder.Services.AddScoped<IComplianceTradeValidator, ComplianceTradeValidator>();

// MassTransit + RabbitMQ (sentiment.shift_detected from SentimentAnalysisService)
var rabbitHost = configuration["RabbitMQ:Host"] ?? "localhost";
var rabbitVHost = configuration["RabbitMQ:VirtualHost"] ?? "/";
var rabbitUser = configuration["RabbitMQ:Username"] ?? "guest";
var rabbitPass = configuration["RabbitMQ:Password"] ?? "guest";
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<SentimentShiftDetectedConsumer>();
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitHost, rabbitVHost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });
        cfg.ReceiveEndpoint("compliance-sentiment-shifts", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();
            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.AIIntelligence", x =>
                {
                    x.RoutingKey = "sentiment.shift_detected.#";
                    x.ExchangeType = "topic";
                });
            }
            e.ConfigureConsumer<SentimentShiftDetectedConsumer>(context);
        });
    });
});

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

await ComplianceSchemaBootstrap.EnsureAsync(
    app.Services.GetRequiredService<Func<NpgsqlConnection>>(),
    CancellationToken.None);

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
    Service = "ComplianceService",
    Status = "Running"
}));

// Compliance endpoints (pre-trade validation + admin)
app.MapComplianceEndpoints();
app.MapAdminComplianceEndpoints();

app.Run();
