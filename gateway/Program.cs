using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to use HTTPS with development certificate
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ConfigureEndpointDefaults(listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1AndHttp2AndHttp3;
    });
    
    // Configure HTTPS on port 5000 with a more reliable approach
    serverOptions.ListenLocalhost(5000, listenOptions =>
    {
        // Try to use the ASP.NET Core default HTTPS certificate
        // This will use the certificate configured via 'dotnet dev-certs https'
        listenOptions.UseHttps();
    });
    
    // Also listen on HTTP port 5001 for flexibility
    serverOptions.ListenLocalhost(5001);
});

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add CORS with more specific settings for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.WithOrigins(
                "http://localhost:3000",
                "https://localhost:3000",
                "http://localhost:3001",
                "https://localhost:3001",
                "http://localhost:5000",
                "https://localhost:5000",
                "http://localhost:5001"
            )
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
        options.Authority = builder.Configuration["Jwt:Authority"];
        options.Audience = builder.Configuration["Jwt:Audience"];
        options.RequireHttpsMetadata = false; // Set to true in production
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
    .AddTransforms(builderContext =>
    {
        // Add custom transforms if needed
    })
    .ConfigureHttpClient((context, handler) =>
    {
        // Configure timeout for upstream services
        handler.Timeout = TimeSpan.FromSeconds(30);
        // Add logging handler
        handler.AddHttpMessageHandler<LoggingHandler>();
    });
    
// Add health checks for upstream services
builder.Services.AddHealthChecks();

var app = builder.Build();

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
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        var routeMatch = context.GetEndpoint()?.DisplayName;
        Log.Information("Routing request: {Method} {Path} -> {RouteMatch}", 
            context.Request.Method, context.Request.Path, routeMatch ?? "unknown");
    }
    await next();
});

app.MapReverseProxy();

// Add a diagnostic endpoint to check upstream services
app.Map("/diagnostics/upstream", async (HttpContext context) =>
{
    var httpClientFactory = context.RequestServices.GetRequiredService<IHttpClientFactory>();
    var client = httpClientFactory.CreateClient();
    client.Timeout = TimeSpan.FromSeconds(5);
    
    var services = new Dictionary<string, string>
    {
        { "Core Platform", "http://localhost:5001/health" },
        { "Identity Service", "http://localhost:5002/health" },
        { "Investor Profile", "http://localhost:5003/health" },
        { "eKYC Service", "http://localhost:5004/health" },
        { "Audit Service", "http://localhost:5005/health" },
        { "Fund Balance", "http://localhost:5006/health" },
        { "Payment Service", "http://localhost:5007/health" },
        { "Notification Service", "http://localhost:5008/health" },
        { "Market Data", "http://localhost:5009/health" },
        { "Trading Service", "http://localhost:5010/health" },
        { "Sentiment Analysis", "http://localhost:5011/health" },
        { "Predictive Analytics", "http://localhost:5012/health" }
    };
    
    var results = new List<object>();
    
    foreach (var service in services)
    {
        try
        {
            var response = await client.GetAsync(service.Value);
            results.Add(new
            {
                Service = service.Key,
                Url = service.Value,
                Status = (int)response.StatusCode,
                IsReachable = response.IsSuccessStatusCode,
                Latency = "N/A" // We could measure this
            });
        }
        catch (Exception ex)
        {
            results.Add(new
            {
                Service = service.Key,
                Url = service.Value,
                Status = 0,
                IsReachable = false,
                Error = ex.Message
            });
        }
    }
    
    return Results.Json(new
    {
        Timestamp = DateTime.UtcNow,
        Gateway = "Unified API Gateway",
        UpstreamServices = results
    });
});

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

// Custom HTTP message handler for logging
public class LoggingHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            Serilog.Log.Debug("Forwarding request to upstream: {Method} {Url}", 
                request.Method, request.RequestUri);
            
            var response = await base.SendAsync(request, cancellationToken);
            
            var elapsed = DateTime.UtcNow - startTime;
            
            if (!response.IsSuccessStatusCode)
            {
                Serilog.Log.Warning("Upstream request failed: {Method} {Url} - {StatusCode} in {ElapsedMs}ms",
                    request.Method, request.RequestUri, response.StatusCode, elapsed.TotalMilliseconds);
            }
            else
            {
                Serilog.Log.Debug("Upstream request succeeded: {Method} {Url} - {StatusCode} in {ElapsedMs}ms",
                    request.Method, request.RequestUri, response.StatusCode, elapsed.TotalMilliseconds);
            }
            return response;
        }
        catch (Exception ex)
        {
            var elapsed = DateTime.UtcNow - startTime;
            Serilog.Log.Error(ex, "Upstream request error: {Method} {Url} after {ElapsedMs}ms", 
                request.Method, request.RequestUri, elapsed.TotalMilliseconds);
            throw;
        }
    }
}
