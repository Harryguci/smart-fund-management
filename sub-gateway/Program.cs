using Microsoft.AspNetCore.Authentication.JwtBearer;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

var corsOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? ["http://localhost:3000", "http://smartfund.ddns.net:3000", "http://smartfund.ddns.net:5000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

var jwtAuthority = builder.Configuration["Jwt:Authority"];
if (!string.IsNullOrWhiteSpace(jwtAuthority))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = jwtAuthority;
            options.Audience = builder.Configuration["Jwt:Audience"];
            options.RequireHttpsMetadata = false;
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("RequireAuthenticated", policy => policy.RequireAuthenticatedUser());
        options.AddPolicy("FinanceAdminOnly", policy =>
            policy.RequireRole("FinanceSpecialist", "Backoffice", "Admin", "admin"));
    });
}

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(transformBuilderContext =>
    {
        transformBuilderContext.AddRequestTransform(transformContext =>
        {
            transformContext.ProxyRequest.Headers.TryAddWithoutValidation(
                "ngrok-skip-browser-warning", "true");
            return ValueTask.CompletedTask;
        });
    });

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRouting();
app.UseCors("AllowAll");

if (!string.IsNullOrWhiteSpace(jwtAuthority))
{
    app.UseAuthentication();
    app.UseAuthorization();

    app.Use(async (context, next) =>
    {
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var sub = context.User.FindFirst("sub")?.Value
                   ?? context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
            if (!string.IsNullOrWhiteSpace(sub))
            {
                context.Request.Headers["X-User-Id"] = sub;
            }

            var roles = context.User.FindAll("role")
                .Concat(context.User.FindAll("http://schemas.microsoft.com/ws/2008/06/identity/claims/role"))
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var roleList = roles.ToList();
            if (roleList.Count > 0)
            {
                context.Request.Headers["X-User-Roles"] = string.Join(",", roleList);
            }
        }

        await next();
    });
}

app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new { service = "sfms-sub-gateway", status = "ok" }));
app.MapReverseProxy().RequireCors("AllowAll");

app.Run();
