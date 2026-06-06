using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using System.Net.Sockets;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel - only use explicit ports if not running in a container
// In containers, we rely on ASPNETCORE_URLS environment variable
if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true")
{
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.ConfigureEndpointDefaults(listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http1AndHttp2AndHttp3;
        });

        serverOptions.ListenLocalhost(5000, listenOptions =>
        {
            // Only try HTTPS if we're in Development and not in a container
            if (builder.Environment.IsDevelopment())
            {
                try { listenOptions.UseHttps(); } catch { /* Ignore if cert not found */ }
            }
        });

        serverOptions.ListenLocalhost(5001);
    });
}

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// CORS: browser calls ngrok/gateway from VPS frontend (e.g. http://152.42.254.211:3000).
var corsOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

if (corsOrigins.Length == 0)
{
    corsOrigins =
    [
        "http://localhost:3000",
        "https://localhost:3000",
        "http://localhost:3001",
        "https://localhost:3001",
        "http://152.42.254.211:3000",
        "https://152.42.254.211:3000",
        "http://smartfund.ddns.net:3000",
        "https://smartfund.ddns.net:3000",
        "http://localhost:5000",
        "https://localhost:5000",
        "http://smartfund.ddns.net:5000",
        "https://smartfund.ddns.net:5000",
        "http://localhost:5001",
    ];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.WithOrigins(corsOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetPreflightMaxAge(TimeSpan.FromSeconds(86400));
        });
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

// Add rate limiting
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtConfig = builder.Configuration.GetSection("Jwt");
        options.Authority = jwtConfig["Authority"] ?? "http://sfms-identity-service:8080";
        options.Audience = jwtConfig["Audience"];
        options.RequireHttpsMetadata = false;
        var additionalValidIssuers = jwtConfig.GetSection("AdditionalValidIssuers").Get<string[]>();

        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = BuildValidIssuers(options.Authority, additionalValidIssuers),
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAuthenticated", policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy("FinanceAdminOnly", policy =>
        policy.RequireRole("FinanceSpecialist", "Backoffice", "Admin", "admin"));
});

// Add OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter())
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter());

// Add YARP Reverse Proxy with custom error handling and logging
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(transformBuilderContext =>
    {
        var usesNgrokTunnel = transformBuilderContext.Cluster?.Destinations?.Values
            .Any(d => d.Address.Contains("ngrok", StringComparison.OrdinalIgnoreCase)) == true;
        if (!usesNgrokTunnel)
        {
            return;
        }

        transformBuilderContext.AddRequestTransform(transformContext =>
        {
            transformContext.ProxyRequest.Headers.TryAddWithoutValidation(
                "ngrok-skip-browser-warning", "true");
            return ValueTask.CompletedTask;
        });
    });


// Add health checks for upstream services
builder.Services.AddHealthChecks();

var app = builder.Build();
var eKycServiceBaseUrl = builder.Configuration["ServiceAddresses:EkycService"] ?? "http://sfms-ekyc-service:8080";

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Only use HTTPS redirection in production
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

// Use CORS - must be after UseRouting and before UseAuthentication
app.UseCors("AllowAll");

// Use rate limiting
app.UseIpRateLimiting();

app.UseAuthentication();
app.UseAuthorization();

// Inject X-User-Id / X-User-Roles / X-User-Name headers for downstream services
// (Python services depend on these, as they don't independently validate ABP JWT tokens)
app.Use(async (context, next) =>
{
    if (context.User?.Identity?.IsAuthenticated == true)
    {
        var sub = context.User.FindFirst("sub")?.Value
               ?? context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
               ?? context.User.Identity.Name;

        if (!string.IsNullOrWhiteSpace(sub))
        {
            context.Request.Headers["X-User-Id"] = sub;
        }

        var roles = context.User.FindAll("role")
            .Concat(context.User.FindAll("http://schemas.microsoft.com/ws/2008/06/identity/claims/role"))
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (roles.Count > 0)
        {
            context.Request.Headers["X-User-Roles"] = string.Join(",", roles);
        }

        var name = context.User.FindFirst("name")?.Value
                ?? context.User.FindFirst("preferred_username")?.Value
                ?? context.User.FindFirst("unique_name")?.Value;
        if (!string.IsNullOrWhiteSpace(name))
        {
            context.Request.Headers["X-User-Name"] = name;
        }
    }

    await next();
});

// Add request logging middleware for debugging
app.Use(async (context, next) =>
{
    var startTime = DateTime.UtcNow;
    var requestId = Guid.NewGuid().ToString();
    context.Items["RequestId"] = requestId;

    Log.Information("[{RequestId}] Request started: {Method} {Path}", requestId, context.Request.Method, context.Request.Path);

    try
    {
        await next();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "[{RequestId}] An unhandled exception occurred", requestId);
        context.Response.StatusCode = 500;
        await context.Response.WriteAsync($"Internal server error. Request ID: {requestId}");
    }

    var elapsed = DateTime.UtcNow - startTime;
    var statusCode = context.Response.StatusCode;

    // Log 502 errors with more details
    if (statusCode == 502)
    {
        Log.Warning("[{RequestId}] Bad Gateway (502) for {Method} {Path} - upstream service may be down",
            requestId, context.Request.Method, context.Request.Path);
    }

    Log.Information("[{RequestId}] Request completed: {Method} {Path} - {StatusCode} in {ElapsedMs}ms",
        requestId, context.Request.Method, context.Request.Path, statusCode, elapsed.TotalMilliseconds);
});

// Add health check endpoint
app.MapHealthChecks("/health");

app.MapControllers();

// Add middleware to log routing decisions
app.Use(async (context, next) =>
{
    var routeMatch = context.GetEndpoint()?.DisplayName;
    Log.Information("Routing request: {Method} {Path} -> {RouteMatch}",
        context.Request.Method, context.Request.Path, routeMatch ?? "unknown");
    await next();
});

app.MapReverseProxy().RequireCors("AllowAll");

// Add a diagnostic endpoint to check upstream services
app.Map("/diagnostics/upstream", async (HttpContext context) =>
{
    var httpClientFactory = context.RequestServices.GetRequiredService<IHttpClientFactory>();
    var client = httpClientFactory.CreateClient();
    client.Timeout = TimeSpan.FromSeconds(3);

    var services = new Dictionary<string, (string Url, int Port)>
    {
        { "Core Platform", ("http://sfms-core-platform:8080/health", 8080) },
        { "Identity Service", ("http://sfms-identity-service:8080/health", 8080) },
        { "Investor Profile", ("http://sfms-investor-profile-service:8080/health", 8080) },
        { "eKYC Service", ($"{eKycServiceBaseUrl.TrimEnd('/')}/health", 8080) },
        { "Audit Service", ("http://sfms-audit-service:8080/health", 8080) },
        { "Fund Balance", ("http://sfms-fund-balance-service:8080/health", 8080) },
        { "Payment Service", ("http://sfms-payment-service:8080/health", 8080) },
        { "Notification Service", ("http://sfms-notification-service:8080/health", 8080) },
        { "Market Data", ("http://sfms-market-data-service:8080/health", 8080) },
        { "Trading Service", ("http://sfms-trading-service:8080/health", 8080) },
        { "Sentiment Analysis", ("http://sfms-sentiment-api:8000/health", 8000) },
        { "Predictive Analytics", ("http://sfms-predictive-analytics-service:8002/health", 8002) }
    };

    var results = new List<object>();

    foreach (var service in services)
    {
        var (url, port) = service.Value;
        try
        {
            // First, check if the port is listening using a TCP connection test
            bool isPortListening = await IsPortListeningAsync("localhost", port, TimeSpan.FromSeconds(1));

            if (!isPortListening)
            {
                results.Add(new
                {
                    Service = service.Key,
                    Port = port,
                    IsPortListening = false,
                    IsReachable = false,
                    Error = $"Port {port} is not listening"
                });
                continue;
            }

            // Try to reach the health endpoint
            var response = await client.GetAsync(url);
            results.Add(new
            {
                Service = service.Key,
                Port = port,
                IsPortListening = true,
                Status = (int)response.StatusCode,
                IsReachable = response.IsSuccessStatusCode,
                Latency = "N/A"
            });
        }
        catch (Exception ex)
        {
            results.Add(new
            {
                Service = service.Key,
                Port = port,
                IsPortListening = false,
                IsReachable = false,
                Error = ex.Message
            });
        }
    }

    return Results.Json(new
    {
        Timestamp = DateTime.UtcNow,
        Gateway = "Unified API Gateway",
        Note = "Only Identity Service (5002) and Audit Service (5005) appear to be listening based on netstat",
        UpstreamServices = results
    });
});

static async Task<bool> IsPortListeningAsync(string host, int port, TimeSpan timeout)
{
    try
    {
        using var tcpClient = new System.Net.Sockets.TcpClient();
        var task = tcpClient.ConnectAsync(host, port);
        var completedTask = await Task.WhenAny(task, Task.Delay(timeout));

        if (completedTask == task && tcpClient.Connected)
        {
            tcpClient.Close();
            return true;
        }
        return false;
    }
    catch
    {
        return false;
    }
}

// Add a catch-all route for debugging
app.Map("/debug/{*path}", (HttpContext context) =>
{
    var requestId = context.Items["RequestId"] as string ?? "unknown";
    return Results.Json(new
    {
        RequestId = requestId,
        Message = "Debug endpoint",
        Path = context.Request.Path,
        Method = context.Request.Method,
        Time = DateTime.UtcNow
    });
});

app.Run();

static string[] BuildValidIssuers(string? authority, string[]? additionalIssuers)
{
    var issuers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    AddIssuerVariants(issuers, authority);
    AddIssuerVariants(issuers, "http://localhost:5000");
    AddIssuerVariants(issuers, "https://localhost:5000");
    AddIssuerVariants(issuers, "http://sfms-api-gateway:8080");

    if (additionalIssuers is not null)
    {
        foreach (var issuer in additionalIssuers)
        {
            AddIssuerVariants(issuers, issuer);
        }
    }

    return issuers.ToArray();
}

static void AddIssuerVariants(HashSet<string> issuers, string? issuer)
{
    if (string.IsNullOrWhiteSpace(issuer))
    {
        return;
    }

    var trimmed = issuer.Trim().TrimEnd('/');
    if (trimmed.Length == 0)
    {
        return;
    }

    issuers.Add(trimmed);
    issuers.Add($"{trimmed}/");
}

