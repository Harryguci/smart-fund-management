using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MassTransit;
using NotificationService.Api.Consumers;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

// Authentication & Authorization (for future REST endpoints)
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

// MassTransit + RabbitMQ consumer for market alerts (SFMS.MarketData)
var rabbitHost = configuration["RabbitMQ:Host"] ?? "localhost";
var rabbitVHost = configuration["RabbitMQ:VirtualHost"] ?? "/";
var rabbitUser = configuration["RabbitMQ:Username"] ?? "guest";
var rabbitPass = configuration["RabbitMQ:Password"] ?? "guest";

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<MarketAlertTriggeredConsumer>();
    x.AddConsumer<SentimentShiftDetectedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitHost, rabbitVHost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });

        cfg.ReceiveEndpoint("notification-market-alerts", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.MarketData", x =>
                {
                    x.RoutingKey = "market.alert.triggered.#";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<MarketAlertTriggeredConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-sentiment-shifts", e =>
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

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));

app.MapGet("/", () => Results.Ok(new
{
    Service = "NotificationService",
    Status = "Running"
}));

app.Run();

