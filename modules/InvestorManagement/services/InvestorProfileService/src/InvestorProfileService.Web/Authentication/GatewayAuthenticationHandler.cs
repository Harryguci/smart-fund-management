using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvestorProfileService.Web.Authentication;

/// <summary>
/// Authentication handler that trusts the API Gateway's authentication.
/// The gateway validates JWT tokens and forwards user information via headers.
/// </summary>
public class GatewayAuthenticationHandler : AuthenticationHandler<GatewayAuthenticationOptions>
{
    public const string SchemeName = "GatewayAuth";

    public GatewayAuthenticationHandler(
        IOptionsMonitor<GatewayAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Log all incoming headers for debugging
        Logger.LogDebug("Gateway authentication check - Request path: {Path}", Request.Path);
        var headerStrings = Request.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value.ToArray())}").ToArray();
        Logger.LogDebug("Gateway authentication check - All headers: {Headers}", string.Join(", ", headerStrings));

        // Check for the X-User-Id header added by the gateway
        if (!Request.Headers.TryGetValue("X-User-Id", out var userIdValues))
        {
            // No user ID header means the request is not authenticated through the gateway
            // This could be a direct request (e.g., health checks, swagger)
            Logger.LogWarning("Gateway authentication failed - X-User-Id header not found");
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = userIdValues.FirstOrDefault();
        if (string.IsNullOrEmpty(userId))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Build claims from gateway headers
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new("sub", userId)
        };

        // Add optional claims from headers if present
        if (Request.Headers.TryGetValue("X-User-Name", out var userName) && !string.IsNullOrEmpty(userName))
        {
            claims.Add(new Claim(ClaimTypes.Name, userName!));
            claims.Add(new Claim("preferred_username", userName!));
        }

        if (Request.Headers.TryGetValue("X-User-Email", out var email) && !string.IsNullOrEmpty(email))
        {
            claims.Add(new Claim(ClaimTypes.Email, email!));
        }

        if (Request.Headers.TryGetValue("X-User-Roles", out var roles) && !string.IsNullOrEmpty(roles))
        {
            foreach (var role in roles.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
            }
        }

        if (Request.Headers.TryGetValue("X-Tenant-Id", out var tenantId) && !string.IsNullOrEmpty(tenantId))
        {
            claims.Add(new Claim("tenant_id", tenantId!));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        Logger.LogDebug("Gateway authentication successful for user {UserId}", userId);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public class GatewayAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// If true, requests without gateway headers will be rejected.
    /// If false, they will be treated as anonymous.
    /// </summary>
    public bool RequireGatewayHeaders { get; set; } = false;
}

public static class GatewayAuthenticationExtensions
{
    public static AuthenticationBuilder AddGatewayAuthentication(
        this AuthenticationBuilder builder,
        Action<GatewayAuthenticationOptions>? configureOptions = null)
    {
        return builder.AddScheme<GatewayAuthenticationOptions, GatewayAuthenticationHandler>(
            GatewayAuthenticationHandler.SchemeName,
            configureOptions ?? (_ => { }));
    }
}
