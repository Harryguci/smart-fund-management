using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using ApiGateway.Middleware;
using ApiGateway.HealthChecks;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "SFMS.ApiGateway")
    .WriteTo.Console()
    .WriteTo.File(
        "logs/gateway-.log",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
    )
    .CreateLogger();

try
{
    Log.Information("Starting SFMS API Gateway");

    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog
    builder.Host.UseSerilog();

    // Add services to the container
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddHttpClient();

    // Configure YARP Reverse Proxy
    builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

    // Configure JWT Authentication
    var authSettings = builder.Configuration.GetSection("Authentication:JwtBearer");
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = authSettings["Authority"];
            options.Audience = authSettings["Audience"];
            options.RequireHttpsMetadata = authSettings.GetValue<bool>("RequireHttpsMetadata");

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = authSettings.GetValue<bool>("ValidateIssuer"),
                ValidateAudience = authSettings.GetValue<bool>("ValidateAudience"),
                ValidateLifetime = authSettings.GetValue<bool>("ValidateLifetime"),
                ClockSkew = TimeSpan.Parse(authSettings["ClockSkew"] ?? "00:05:00")
            };

            options.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    Log.Warning("Authentication failed: {Error}", context.Exception.Message);
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    var userId = context.Principal?.FindFirst("sub")?.Value;
                    Log.Information("Token validated for user: {UserId}", userId);
                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("RequireAuthenticated", policy =>
            policy.RequireAuthenticatedUser());
        options.AddPolicy("AdminOnly", policy =>
            policy.RequireRole("Admin"));
        options.AddPolicy("InvestorOnly", policy =>
            policy.RequireRole("Investor"));
    });

    // Configure Rate Limiting
    builder.Services.AddMemoryCache();
    builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
    builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
    builder.Services.AddInMemoryRateLimiting();
    builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

    // Configure CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultCorsPolicy", policy =>
        {
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? new[] { "http://localhost:3000" };

            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials()
                  .WithExposedHeaders("X-Total-Count", "X-Request-Id");
        });
    });

    // Configure OpenTelemetry
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("SFMS.ApiGateway"))
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation()
            .AddSource("Yarp.ReverseProxy")
            .AddConsoleExporter());

    // Add Health Checks
    builder.Services.AddHealthChecks()
        .AddCheck<ServiceHealthCheck>("Backend Services");

    // Register custom middleware
    builder.Services.AddScoped<RequestLoggingMiddleware>();
    builder.Services.AddScoped<ExceptionHandlingMiddleware>();

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // Security Headers
    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
        context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'");
        await next();
    });

    // HTTPS Redirection
    app.UseHttpsRedirection();

    // CORS
    app.UseCors("DefaultCorsPolicy");

    // Custom Middleware
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();

    // Rate Limiting
    app.UseIpRateLimiting();

    // Authentication & Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // Health Checks
    app.MapHealthChecks("/health");
    app.MapHealthChecks("/health-status");

    // Map Controllers
    app.MapControllers();

    // YARP Reverse Proxy
    app.MapReverseProxy(proxyPipeline =>
    {
        proxyPipeline.Use(async (context, next) =>
        {
            // Add custom headers to requests
            context.Request.Headers.Append("X-Gateway-Version", "1.0");
            context.Request.Headers.Append("X-Request-Timestamp", DateTimeOffset.UtcNow.ToString("o"));

            // Add correlation ID
            var requestId = Guid.NewGuid().ToString();
            context.Request.Headers.Append("X-Gateway-Request-Id", requestId);
            context.Response.Headers.Append("X-Request-Id", requestId);

            // Forward user ID if authenticated
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userId = context.User.FindFirst("sub")?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    context.Request.Headers.Append("X-User-Id", userId);
                }
            }

            await next();
        });
    });

    // Default route
    app.MapGet("/", () => new
    {
        Service = "SFMS API Gateway",
        Version = "1.0",
        Status = "Running",
        Timestamp = DateTimeOffset.UtcNow
    });

    Log.Information("SFMS API Gateway started successfully");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "SFMS API Gateway terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
