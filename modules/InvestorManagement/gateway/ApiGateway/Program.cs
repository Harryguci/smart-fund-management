using System.Linq;
using System.Security.Claims;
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
            policy.RequireRole("Admin", "admin"));
        options.AddPolicy("InvestorOnly", policy =>
            policy.RequireRole("Investor"));
        options.AddPolicy("FinanceAdminOnly", policy =>
            policy.RequireRole("FinanceSpecialist", "Backoffice", "Admin", "admin"));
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

    // HTTPS Redirection - Disabled in container
    // app.UseHttpsRedirection();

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

            // Forward Authorization header to backend services - they validate JWT tokens directly
            // Backend services use JWT Bearer authentication with IdentityService
            // The Authorization header will be forwarded automatically by YARP

            // Forward user information from JWT claims to backend services (optional headers for logging/tracing)
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var claims = context.User.Claims;
                
                // Log all claim types for debugging
                var claimTypes = string.Join(", ", claims.Select(c => c.Type).Distinct());
                Log.Information("User authenticated, forwarding headers. Claims found: {ClaimTypes}", claimTypes);
                
                // Forward user ID (optional - for logging/tracing headers)
                // Backend services validate JWT tokens directly, so these headers are optional
                var userId = claims.FirstOrDefault(c => c.Type == "sub")?.Value
                    ?? claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value
                    ?? claims.FirstOrDefault(c => c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
                    ?? claims.FirstOrDefault(c => c.Type == "user_id")?.Value;
                    
                if (!string.IsNullOrEmpty(userId))
                {
                    context.Request.Headers["X-User-Id"] = userId;
                    Log.Information("Set X-User-Id header: {UserId}", userId);
                }
                else
                {
                    Log.Error("User authenticated but user ID claim not found. Available claims: {ClaimTypes}", claimTypes);
                    // Log all claims with values for debugging
                    foreach (var claim in claims)
                    {
                        Log.Debug("Claim: {Type} = {Value}", claim.Type, claim.Value);
                    }
                }
                
                // Keep the Authorization header so backend services can validate JWT tokens directly

                // Forward user name (optional)
                var userName = claims.FirstOrDefault(c => c.Type == "preferred_username")?.Value
                    ?? claims.FirstOrDefault(c => c.Type == "unique_name")?.Value;
                if (!string.IsNullOrEmpty(userName))
                {
                    context.Request.Headers["X-User-Name"] = userName;
                }

                // Forward user email (optional)
                var email = claims.FirstOrDefault(c => c.Type == "email")?.Value;
                if (!string.IsNullOrEmpty(email))
                {
                    context.Request.Headers["X-User-Email"] = email;
                }

                // Forward user roles (optional - comma-separated)
                var roles = claims.Where(c => c.Type == "role" || c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
                    .Select(c => c.Value)
                    .Where(r => !string.IsNullOrEmpty(r))
                    .ToList();
                if (roles.Any())
                {
                    context.Request.Headers["X-User-Roles"] = string.Join(",", roles);
                }

                // Forward tenant ID (optional)
                var tenantId = claims.FirstOrDefault(c => c.Type == "oi_tkn_id" || c.Type == "tenant_id")?.Value;
                if (!string.IsNullOrEmpty(tenantId))
                {
                    context.Request.Headers["X-Tenant-Id"] = tenantId;
                }
                
                Log.Information("Headers forwarded - X-User-Id: {UserId}, X-User-Name: {UserName}, X-User-Email: {Email}, X-User-Roles: {Roles}", 
                    userId, userName, email, roles.Any() ? string.Join(",", roles) : "none");
            }
            else
            {
                Log.Warning("User not authenticated when forwarding request to {Path}", context.Request.Path);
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
