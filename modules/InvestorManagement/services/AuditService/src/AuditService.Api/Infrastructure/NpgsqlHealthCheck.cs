using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace AuditService.Api.Infrastructure;

internal sealed class NpgsqlHealthCheck(Func<NpgsqlConnection> connectionFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = connectionFactory();
            await connection.OpenAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(exception: ex);
        }
    }
}
