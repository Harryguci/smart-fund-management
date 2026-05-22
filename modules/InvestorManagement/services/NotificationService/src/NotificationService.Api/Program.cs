using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MassTransit;
using Npgsql;
using NotificationService.Api.Auth;
using NotificationService.Api.Consumers;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts.Events;
using System.Security.Claims;
using System.Linq;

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

var connectionString = configuration.GetConnectionString("Default");
builder.Services.AddSingleton<Func<NpgsqlConnection>>(_ =>
    () => new NpgsqlConnection(connectionString));
builder.Services.AddScoped<INotificationRepository, DapperNotificationRepository>();
builder.Services.AddScoped<INotificationIngestionService, NotificationIngestionService>();
builder.Services.AddScoped<INotificationOrchestrator, NotificationOrchestrator>();
builder.Services.AddSingleton<ITemplateRenderService, TemplateRenderService>();
builder.Services.AddSingleton<INotificationPreferenceService, NotificationPreferenceService>();
builder.Services.AddSingleton<INotificationRateLimitService, NotificationRateLimitService>();
builder.Services.AddSingleton<IChannelSender, MockEmailSender>();
builder.Services.AddSingleton<IChannelSender, MockSmsSender>();
builder.Services.AddSingleton<IChannelSender, MockPushSender>();
builder.Services.AddHostedService<NotificationDeliveryWorker>();
builder.Services.Configure<BroadcastOptions>(configuration.GetSection(BroadcastOptions.SectionName));
builder.Services.Configure<NotificationTargetOptions>(configuration.GetSection(NotificationTargetOptions.SectionName));
builder.Services.AddSingleton<IFinanceStaffRoleResolver, FinanceStaffRoleResolver>();
builder.Services.AddScoped<INavCalculatedNotificationHandler, NavCalculatedNotificationHandler>();
builder.Services.AddScoped<INotificationBroadcastService, NotificationBroadcastService>();

// MassTransit + RabbitMQ consumer for market alerts (SFMS.MarketData)
var rabbitSection = configuration.GetSection("RabbitMQ");
var rabbitHost = rabbitSection["Host"]
    ?? rabbitSection.GetSection("Connections:Default")["HostName"]
    ?? "localhost";
var rabbitVHost = rabbitSection["VirtualHost"]
    ?? rabbitSection.GetSection("Connections:Default")["VirtualHost"]
    ?? "/";
var rabbitUser = rabbitSection["Username"]
    ?? rabbitSection.GetSection("Connections:Default")["UserName"]
    ?? "guest";
var rabbitPass = rabbitSection["Password"]
    ?? rabbitSection.GetSection("Connections:Default")["Password"]
    ?? "guest";

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<MarketAlertTriggeredConsumer>();
    x.AddConsumer<SentimentShiftDetectedConsumer>();
    x.AddConsumer<PaymentDepositConfirmedConsumer>();
    x.AddConsumer<PaymentWithdrawConfirmedConsumer>();
    x.AddConsumer<CertificateRequestStatusChangedConsumer>();
    x.AddConsumer<InvestorRegisteredConsumer>();
    x.AddConsumer<NavCalculatedConsumer>();
    x.AddConsumer<RecommendationRunCompletedConsumer>();
    x.AddConsumer<NavReportPublishedConsumer>();
    x.AddConsumer<InvestorStatusChangedConsumer>();
    x.AddConsumer<SpecialistRegistrationApprovedConsumer>();
    x.AddConsumer<ComplianceReviewCompletedConsumer>();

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

        cfg.ReceiveEndpoint("notification-payment-confirmed", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.Payments", x =>
                {
                    x.RoutingKey = "payments.deposit.confirmed";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<PaymentDepositConfirmedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-certificate-status", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.FundBalance", x =>
                {
                    x.RoutingKey = "fund.certificate.request.status.changed.#";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<CertificateRequestStatusChangedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-investor-registered", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.InvestorManagement", x =>
                {
                    x.RoutingKey = "investor.registered";
                    x.ExchangeType = "direct";
                });
            }

            e.ConfigureConsumer<InvestorRegisteredConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-nav-calculated", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.FundBalance", x =>
                {
                    x.RoutingKey = "fund.nav.calculated.#";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<NavCalculatedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-recommendation-completed", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.AIIntelligence", x =>
                {
                    x.RoutingKey = "ai.recommendations.run.completed";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<RecommendationRunCompletedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-nav-report-published", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.FundBalance", x =>
                {
                    x.RoutingKey = "fund.nav.report.published";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<NavReportPublishedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-investor-status", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.InvestorManagement", x =>
                {
                    x.RoutingKey = "investor.status.changed";
                    x.ExchangeType = "direct";
                });
            }

            e.ConfigureConsumer<InvestorStatusChangedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-specialist-approved", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.InvestorManagement", x =>
                {
                    x.RoutingKey = "specialist.registration.approved";
                    x.ExchangeType = "direct";
                });
            }

            e.ConfigureConsumer<SpecialistRegistrationApprovedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-compliance-review", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.InvestorManagement", x =>
                {
                    x.RoutingKey = "compliance.review.completed";
                    x.ExchangeType = "direct";
                });
            }

            e.ConfigureConsumer<ComplianceReviewCompletedConsumer>(context);
        });

        cfg.ReceiveEndpoint("notification-payment-withdraw", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.Payments", x =>
                {
                    x.RoutingKey = "payments.withdraw.confirmed";
                    x.ExchangeType = "topic";
                });
            }

            e.ConfigureConsumer<PaymentWithdrawConfirmedConsumer>(context);
        });
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

if (!string.IsNullOrWhiteSpace(connectionString))
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var command = conn.CreateCommand();
    command.CommandText = """
        create extension if not exists pgcrypto;

        create table if not exists notifications (
            id uuid primary key,
            recipient_type varchar(16) not null,
            recipient_key varchar(128) not null,
            channel varchar(16) not null default 'inapp',
            title varchar(200) not null,
            body text not null,
            category varchar(64) not null,
            severity varchar(32) not null,
            source_event varchar(128) not null,
            source_correlation_id varchar(256) not null,
            template_key varchar(128) null,
            variables_json jsonb null,
            created_at timestamptz not null,
            read_at timestamptz null
        );

        create unique index if not exists ux_notifications_dedupe
            on notifications (source_event, source_correlation_id, recipient_type, recipient_key, channel);

        create index if not exists ix_notifications_recipient_created
            on notifications (recipient_type, recipient_key, channel, created_at desc);

        create table if not exists notification_deliveries (
            id uuid primary key,
            notification_id uuid not null references notifications(id) on delete cascade,
            channel varchar(16) not null,
            status varchar(32) not null,
            attempt_count int not null default 0,
            next_attempt_at timestamptz not null,
            provider_message_id varchar(256) null,
            last_error text null,
            updated_at timestamptz not null
        );

        create index if not exists ix_notification_deliveries_pending
            on notification_deliveries (status, next_attempt_at asc);

        create table if not exists notification_delivery_logs (
            id uuid primary key,
            delivery_id uuid not null references notification_deliveries(id) on delete cascade,
            event_name varchar(32) not null,
            metadata_json jsonb null,
            created_at timestamptz not null
        );

        create table if not exists notification_templates (
            id uuid primary key,
            template_key varchar(128) not null,
            channel varchar(16) not null,
            title_template varchar(200) not null,
            body_template text not null,
            is_active bool not null default true,
            version int not null default 1,
            created_at timestamptz not null
        );

        create unique index if not exists ux_notification_templates_key_ver
            on notification_templates (template_key, channel, version);

        create table if not exists notification_preferences (
            id uuid primary key,
            recipient_type varchar(16) not null,
            recipient_key varchar(128) not null,
            channel varchar(16) not null,
            category varchar(64) not null,
            is_enabled bool not null default true,
            updated_at timestamptz not null
        );

        create unique index if not exists ux_notification_preferences_target
            on notification_preferences (recipient_type, recipient_key, channel, category);
        """;
    await command.ExecuteNonQueryAsync();
}

// Do not use UseHttpsRedirection: the browser talks only to the API Gateway (CORS + TLS).
// The gateway may call this service over HTTP (e.g. http://localhost:5201 in Development).
// A redirect to this app's HTTPS port would send the browser off the gateway and break CORS.

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/metrics/notifications", () => Results.Ok(new
{
    service = "NotificationService",
    pipeline = "worker",
    channels = new[] { "inapp", "email", "sms", "push" }
}));

app.MapGet("/", () => Results.Ok(new
{
    Service = "NotificationService",
    Status = "Running"
}));

var notifications = app.MapGroup("/api/notifications")
    .WithTags("Notifications")
    .RequireAuthorization();

notifications.MapGet("/me", async (
    HttpContext httpContext,
    INotificationRepository repository,
    bool unreadOnly = false,
    int limit = 30,
    int offset = 0,
    CancellationToken ct = default) =>
{
    var userId = ResolveUserId(httpContext.User);
    var roleKeys = ResolveRoles(httpContext.User);
    if (userId is null)
    {
        return Results.Forbid();
    }

    var rows = await repository.GetForUserAsync(userId.Value, roleKeys, unreadOnly, limit, offset, ct);
    return Results.Ok(new NotificationsListResponse(rows.Select(NotificationDtoMapper.ToDto).ToArray(), Math.Clamp(limit, 1, 200), Math.Max(0, offset)));
});

notifications.MapGet("/me/unread-count", async (
    HttpContext httpContext,
    INotificationRepository repository,
    CancellationToken ct) =>
{
    var userId = ResolveUserId(httpContext.User);
    if (userId is null)
    {
        return Results.Forbid();
    }

    var roles = ResolveRoles(httpContext.User);
    var count = await repository.GetUnreadCountAsync(userId.Value, roles, ct);
    return Results.Ok(new NotificationUnreadCountResponse(count));
});

notifications.MapPost("/{id:guid}/read", async (
    Guid id,
    HttpContext httpContext,
    INotificationRepository repository,
    CancellationToken ct) =>
{
    var userId = ResolveUserId(httpContext.User);
    if (userId is null)
    {
        return Results.Forbid();
    }

    var roles = ResolveRoles(httpContext.User);
    var updated = await repository.MarkReadAsync(id, userId.Value, roles, ct);
    return updated ? Results.NoContent() : Results.NotFound();
});

notifications.MapPost("/me/read-all", async (
    HttpContext httpContext,
    INotificationRepository repository,
    CancellationToken ct) =>
{
    var userId = ResolveUserId(httpContext.User);
    if (userId is null)
    {
        return Results.Forbid();
    }

    var roles = ResolveRoles(httpContext.User);
    var updated = await repository.MarkAllReadAsync(userId.Value, roles, ct);
    return Results.Ok(new { updated });
});

notifications.MapPost("/admin/broadcast", async (
    HttpContext httpContext,
    NotificationBroadcastRequest body,
    INotificationBroadcastService broadcastService,
    CancellationToken ct) =>
{
    var perm = NotificationBroadcastService.NotificationsAdminPermission;

    if (!PermissionClaims.UserCanPostNotificationBroadcast(httpContext.User, perm))
    {
        return Results.Forbid();
    }

    var operatorSub = httpContext.User.FindFirst("sub")?.Value
        ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(operatorSub))
    {
        return Results.Forbid();
    }

    try
    {
        var result = await broadcastService.BroadcastAsync(body, operatorSub, ct);
        return Results.Ok(result);
    }
    catch (BroadcastValidationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

var internalNotifications = app.MapGroup("/api/internal/notifications")
    .WithTags("InternalNotifications")
    .RequireAuthorization();

internalNotifications.MapPost("/send", async (
    HttpContext httpContext,
    SendNotificationCommand command,
    INotificationOrchestrator orchestrator,
    CancellationToken ct) =>
{
    if (!IsInternalServiceRequest(httpContext.User))
    {
        return Results.Forbid();
    }
    var result = await orchestrator.EnqueueAsync(command, ct);
    return Results.Ok(result);
});

internalNotifications.MapPost("/send-otp", async (
    HttpContext httpContext,
    SendOtpDeliveryCommand command,
    INotificationOrchestrator orchestrator,
    CancellationToken ct) =>
{
    if (!IsInternalServiceRequest(httpContext.User))
    {
        return Results.Forbid();
    }
    var result = await orchestrator.EnqueueOtpDeliveryAsync(command, ct);
    return Results.Ok(result);
});

internalNotifications.MapPost("/events/nav-calculated", async (
    HttpContext httpContext,
    NavCalculatedEvent payload,
    INavCalculatedNotificationHandler handler,
    CancellationToken ct) =>
{
    if (!IsInternalServiceRequest(httpContext.User))
    {
        return Results.Forbid();
    }

    await handler.HandleAsync(payload, ct);
    return Results.Accepted();
});

app.Run();

static Guid? ResolveUserId(ClaimsPrincipal user)
{
    var raw = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    return Guid.TryParse(raw, out var id) ? id : null;
}

static IReadOnlyCollection<string> ResolveRoles(ClaimsPrincipal user) =>
    JwtRoleClaims.GetNormalizedRoleKeys(user);

static bool IsInternalServiceRequest(ClaimsPrincipal user)
{
    if (user.Identity?.IsAuthenticated != true)
    {
        return false;
    }

    var hasClientId = user.Claims.Any(c => c.Type.Equals("client_id", StringComparison.OrdinalIgnoreCase));
    return hasClientId || PermissionClaims.HasFinanceStaffRole(user);
}
