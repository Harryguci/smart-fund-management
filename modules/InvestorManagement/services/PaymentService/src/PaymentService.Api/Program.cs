using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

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

// Payment Services DI
builder.Services.AddScoped<PaymentService.Api.Repositories.IPaymentTransactionRepository, PaymentService.Api.Repositories.PaymentTransactionRepository>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.Stripe.StripePaymentGateway>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.BankTransfer.BankTransferGateway>();
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.VNPay.VNPayGateway>(); // Mock Add
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGateway, PaymentService.Api.Providers.Momo.MomoGateway>(); // Mock Add
builder.Services.AddScoped<PaymentService.Api.Interfaces.IPaymentGatewayFactory, PaymentService.Api.Providers.PaymentGatewayFactory>();
builder.Services.AddScoped<PaymentService.Api.Services.IPaymentIntegrationService, PaymentService.Api.Services.PaymentIntegrationService>();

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
    Service = "PaymentService",
    Status = "Running"
}));

// Map API Endpoints
PaymentService.Api.Endpoints.PaymentEndpoints.MapPaymentEndpoints(app);

app.Run();
