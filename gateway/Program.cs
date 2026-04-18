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
    
    // Configure HTTPS on port 5000
    serverOptions.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.UseHttps(httpsOptions =>
        {
            // For development, we can use the ASP.NET Core development certificate
            // Make sure to run 'dotnet dev-certs https --trust' to trust the certificate
            httpsOptions.ServerCertificateSelector = (context, host) =>
            {
                return LoadDevelopmentCertificate();
            };
        });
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
                "http://localhost:5000",
                "https://localhost:5000"
            )
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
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

// Add YARP Reverse Proxy with custom error handling
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        // Add custom transforms if needed
    });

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

// Add error handling middleware
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An unhandled exception occurred");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsync("Internal server error");
    }
});

app.MapControllers();
app.MapReverseProxy();

app.Run();

// Helper function to load development certificate
static X509Certificate2 LoadDevelopmentCertificate()
{
    // Try to load the ASP.NET Core development certificate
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
    
    // Fallback: create a self-signed certificate for development
    // In production, you should use a proper certificate
    return null;
}
