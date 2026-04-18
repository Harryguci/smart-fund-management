// Custom HTTP message handler for logging
public class LoggingHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                Serilog.Log.Warning("Upstream request failed: {Method} {Url} - {StatusCode}", 
                    request.Method, request.RequestUri, response.StatusCode);
            }
            return response;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Upstream request error: {Method} {Url}", request.Method, request.RequestUri);
            throw;
        }
    }
}

// Helper function to load development certificate
static X509Certificate2 LoadDevelopmentCertificate()
{
    try
    {
        // First, try to use the ASP.NET Core development certificate
        // This is the same certificate used when running with 'dotnet run' in development
        var devCert = GetAspNetCoreHttpsDevelopmentCertificate();
        if (devCert != null)
        {
            return devCert;
        }
        
        // If not found, try to load from the local machine store
        using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
        {
            store.Open(OpenFlags.ReadOnly);
            
            // Look for certificates with "localhost" in the subject or SAN
            var certificates = store.Certificates.Find(X509FindType.FindBySubjectName, "localhost", validOnly: false);
            if (certificates.Count == 0)
            {
                certificates = store.Certificates.Find(X509FindType.FindBySubjectName, "localhost", validOnly: false);
            }
            
            // Also look for development certificates
            foreach (var cert in store.Certificates)
            {
                if (cert.Subject.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                    cert.Subject.Contains("development", StringComparison.OrdinalIgnoreCase) ||
                    cert.FriendlyName.Contains("development", StringComparison.OrdinalIgnoreCase))
                {
                    return cert;
                }
            }
        }
        
        // If still not found, log and return null (Kestrel will handle the error)
        Console.WriteLine("WARNING: No development certificate found. HTTPS may not work properly.");
        Console.WriteLine("Run 'dotnet dev-certs https --trust' to create and trust a development certificate.");
        return null;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"ERROR loading development certificate: {ex.Message}");
        return null;
    }
}

static X509Certificate2 GetAspNetCoreHttpsDevelopmentCertificate()
{
    // The ASP.NET Core development certificate is typically stored with a specific OID
    const string aspNetHttpsOid = "1.3.6.1.4.1.311.84.1.1";
    const string aspNetHttpsOidFriendlyName = "ASP.NET Core HTTPS development certificate";
    
    using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
    {
        store.Open(OpenFlags.ReadOnly);
        var certificates = store.Certificates.Find(
            X509FindType.FindByExtension,
            aspNetHttpsOid,
            validOnly: false);
        
        if (certificates.Count > 0)
        {
            return certificates[0];
        }
    }
    
    // Also check LocalMachine store
    using (var store = new X509Store(StoreName.My, StoreLocation.LocalMachine))
    {
        store.Open(OpenFlags.ReadOnly);
        var certificates = store.Certificates.Find(
            X509FindType.FindByExtension,
            aspNetHttpsOid,
            validOnly: false);
        
        if (certificates.Count > 0)
        {
            return certificates[0];
        }
    }
    
    return null;
}

using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using System.Security.Cryptography.X509Certificates;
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
        // Log HTTP client errors
        handler.AddHttpMessageHandler(() => new LoggingHandler());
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
app.MapReverseProxy();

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
