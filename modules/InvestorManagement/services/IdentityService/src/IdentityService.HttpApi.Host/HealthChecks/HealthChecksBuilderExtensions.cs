using System;
using System.IO;
using System.Text.Json;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.HealthChecks;

public static class HealthChecksBuilderExtensions
{
    public static void AddIdentityServiceHealthChecks(this IServiceCollection services)
    {
        // Add your health checks here
        var healthChecksBuilder = services.AddHealthChecks();
        healthChecksBuilder.AddCheck<IdentityServiceDatabaseCheck>("IdentityService DbContext Check", tags: new string[] { "database" });

        services.ConfigureHealthCheckEndpoint("/health-status");

        var configuration = services.GetConfiguration();
        var healthCheckUrl = configuration["App:HealthCheckUrl"];

        if (string.IsNullOrEmpty(healthCheckUrl))
        {
            healthCheckUrl = "/health-status";
        }

        var uiEndpoint = configuration["App:HealthUiCheckUrl"] ?? healthCheckUrl;
        uiEndpoint = ResolveHealthChecksUiCollectorUrl(uiEndpoint, configuration);

        var healthChecksUiBuilder = services.AddHealthChecksUI(settings =>
        {
            settings.AddHealthCheckEndpoint("IdentityService Health Status", uiEndpoint);
        });

        // Set your HealthCheck UI Storage here
        healthChecksUiBuilder.AddInMemoryStorage();

        services.MapHealthChecksUiEndpoints(options =>
        {
            options.UIPath = "/health-ui";
            options.ApiPath = "/health-api";
        });
    }

    private static IServiceCollection ConfigureHealthCheckEndpoint(this IServiceCollection services, string path)
    {
        services.Configure<AbpEndpointRouterOptions>(options =>
        {
            options.EndpointConfigureActions.Add(endpointContext =>
            {
                endpointContext.Endpoints.MapHealthChecks(
                    new PathString(path.EnsureStartsWith('/')),
                    new HealthCheckOptions
                    {
                        Predicate = _ => true,
                        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
                        AllowCachingResponses = false,
                    });
            });
        });

        return services;
    }

    private static IServiceCollection MapHealthChecksUiEndpoints(this IServiceCollection services, Action<global::HealthChecks.UI.Configuration.Options>? setupOption = null)
    {
        services.Configure<AbpEndpointRouterOptions>(routerOptions =>
        {
            routerOptions.EndpointConfigureActions.Add(endpointContext =>
            {
                endpointContext.Endpoints.MapHealthChecksUI(setupOption);
            });
        });

        return services;
    }

    /// <summary>
    /// HealthChecks.UI uses HttpClient with the configured URI. Relative URLs are resolved against
    /// Kestrel listen addresses (e.g. http://[::]:8080), which are not valid client targets and throw.
    /// Use an explicit loopback URL when the setting is a path or uses a wildcard bind host.
    /// </summary>
    private static string ResolveHealthChecksUiCollectorUrl(string endpoint, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            endpoint = "/health-status";
        }

        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var absolute) &&
            !string.IsNullOrEmpty(absolute.Host) &&
            absolute.Host is not ("+" or "*" or "0.0.0.0" or "::" or "[::]"))
        {
            // #region agent log
            try
            {
                var line = JsonSerializer.Serialize(new
                {
                    sessionId = "905b9b",
                    hypothesisId = "H1",
                    location = "HealthChecksBuilderExtensions.ResolveHealthChecksUiCollectorUrl:absolute",
                    message = "HealthChecks UI collector URL (absolute, unchanged)",
                    data = new { endpoint },
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                });
                File.AppendAllText(@"e:\Finace\SmartFund\debug-905b9b.log", line + Environment.NewLine);
            }
            catch
            {
                // ignore debug log failures
            }
            // #endregion

            return endpoint;
        }

        // Absolute URL with a wildcard/unspecified host: keep path/query, rebuild on loopback.
        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var badHost) &&
            badHost.Scheme is "http" or "https")
        {
            var pathAndQuery = string.IsNullOrEmpty(badHost.PathAndQuery) || badHost.PathAndQuery == "/"
                ? "/health-status"
                : badHost.PathAndQuery;
            endpoint = pathAndQuery;
        }

        var path = endpoint.StartsWith('/') ? endpoint : "/" + endpoint;

        var urls = FirstNonWhiteSpace(
            configuration["urls"],
            Environment.GetEnvironmentVariable("ASPNETCORE_URLS"));

        if (string.IsNullOrWhiteSpace(urls))
        {
            var httpPorts = Environment.GetEnvironmentVariable("HTTP_PORTS");
            if (!string.IsNullOrWhiteSpace(httpPorts))
            {
                var port = httpPorts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0];
                urls = $"http://127.0.0.1:{port}";
            }
        }

        if (string.IsNullOrWhiteSpace(urls))
        {
            urls = "http://127.0.0.1:8080";
        }

        foreach (var raw in urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = raw
                .Replace("http://+", "http://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                .Replace("https://+", "https://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                .Replace("http://*", "http://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                .Replace("https://*", "https://127.0.0.1", StringComparison.OrdinalIgnoreCase)
                .Replace("http://0.0.0.0:", "http://127.0.0.1:", StringComparison.OrdinalIgnoreCase)
                .Replace("https://0.0.0.0:", "https://127.0.0.1:", StringComparison.OrdinalIgnoreCase)
                .Replace("http://[::]:", "http://127.0.0.1:", StringComparison.OrdinalIgnoreCase)
                .Replace("https://[::]:", "https://127.0.0.1:", StringComparison.OrdinalIgnoreCase);

            if (Uri.TryCreate(candidate, UriKind.Absolute, out var baseUri) &&
                baseUri.Scheme is "http" or "https")
            {
                var port = baseUri.IsDefaultPort
                    ? (baseUri.Scheme == "https" ? 443 : 80)
                    : baseUri.Port;
                // Dev HTTPS certs typically match "localhost", not "127.0.0.1" (RemoteCertificateNameMismatch).
                var loopbackHost = baseUri.Scheme == "https" ? "localhost" : "127.0.0.1";
                var resolved = $"{baseUri.Scheme}://{loopbackHost}:{port}{path}";

                // #region agent log
                try
                {
                    var line = JsonSerializer.Serialize(new
                    {
                        sessionId = "905b9b",
                        hypothesisId = "H1",
                        location = "HealthChecksBuilderExtensions.ResolveHealthChecksUiCollectorUrl:built",
                        message = "HealthChecks UI collector URL (rebuilt from urls)",
                        data = new { candidate, resolved, scheme = baseUri.Scheme.ToString(), port },
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    });
                    File.AppendAllText(@"e:\Finace\SmartFund\debug-905b9b.log", line + Environment.NewLine);
                }
                catch
                {
                    // ignore debug log failures
                }
                // #endregion

                return resolved;
            }
        }

        // #region agent log
        try
        {
            var fallback = $"http://127.0.0.1:8080{path}";
            var line = JsonSerializer.Serialize(new
            {
                sessionId = "905b9b",
                hypothesisId = "H5",
                location = "HealthChecksBuilderExtensions.ResolveHealthChecksUiCollectorUrl:fallback",
                message = "HealthChecks UI collector URL (fallback)",
                data = new { fallback },
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            });
            File.AppendAllText(@"e:\Finace\SmartFund\debug-905b9b.log", line + Environment.NewLine);
        }
        catch
        {
            // ignore debug log failures
        }
        // #endregion

        return $"http://127.0.0.1:8080{path}";
    }

    private static string? FirstNonWhiteSpace(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v))
            {
                return v;
            }
        }

        return null;
    }
}
