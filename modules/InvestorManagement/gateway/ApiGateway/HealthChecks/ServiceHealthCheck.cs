using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

namespace ApiGateway.HealthChecks;

public class ServiceHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public ServiceHealthCheck(IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var services = _configuration.GetSection("ReverseProxy:Clusters")
            .GetChildren()
            .ToDictionary(
                cluster => cluster.Key,
                cluster => cluster.GetSection("Destinations:primary:Address").Value ?? string.Empty
            );

        var healthyServices = new List<string>();
        var unhealthyServices = new Dictionary<string, string>();

        foreach (var (serviceName, serviceUrl) in services)
        {
            if (string.IsNullOrEmpty(serviceUrl))
            {
                unhealthyServices[serviceName] = "Service URL not configured";
                continue;
            }

            try
            {
                using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var healthUrl = $"{serviceUrl}/health-status";

                var response = await httpClient.GetAsync(healthUrl, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    healthyServices.Add(serviceName);
                    Log.Debug("Health check passed for {ServiceName}", serviceName);
                }
                else
                {
                    unhealthyServices[serviceName] = $"Health check returned {response.StatusCode}";
                    Log.Warning(
                        "Health check failed for {ServiceName}: {StatusCode}",
                        serviceName,
                        response.StatusCode
                    );
                }
            }
            catch (Exception ex)
            {
                unhealthyServices[serviceName] = ex.Message;
                Log.Warning(
                    ex,
                    "Health check failed for {ServiceName}",
                    serviceName
                );
            }
        }

        var data = new Dictionary<string, object>
        {
            ["healthy_services"] = healthyServices,
            ["unhealthy_services"] = unhealthyServices,
            ["total_services"] = services.Count,
            ["healthy_count"] = healthyServices.Count,
            ["unhealthy_count"] = unhealthyServices.Count,
            ["timestamp"] = DateTimeOffset.UtcNow
        };

        if (unhealthyServices.Count == services.Count && services.Count > 0)
        {
            return HealthCheckResult.Unhealthy(
                "All backend services are unavailable",
                data: data
            );
        }

        if (unhealthyServices.Count > 0)
        {
            return HealthCheckResult.Degraded(
                $"{unhealthyServices.Count} service(s) unavailable",
                data: data
            );
        }

        return HealthCheckResult.Healthy(
            "All backend services are healthy",
            data: data
        );
    }
}
