using Dapper;
using ETLPipelineService.Core.Contracts.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Infrastructure.Services;

public sealed class EtlWatermarkStore : IPipelineCheckpointStore
{
    private readonly string _connectionString;
    private readonly ILogger<EtlWatermarkStore> _logger;

    public EtlWatermarkStore(IConfiguration configuration, ILogger<EtlWatermarkStore> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        _logger = logger;
    }

    public async Task<DateOnly?> GetLatestSnapshotDateAsync(
        string pipelineName,
        string providerName,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default)
    {
        var value = await GetWatermarkAsync(
            pipelineName,
            providerName,
            tenantId,
            fundId,
            watermarkType,
            ct);

        if (DateOnly.TryParse(value, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    public async Task UpsertLatestSnapshotDateAsync(
        string pipelineName,
        string providerName,
        DateOnly snapshotDate,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default)
    {
        await UpsertWatermarkAsync(
            pipelineName,
            providerName,
            snapshotDate.ToString("yyyy-MM-dd"),
            tenantId,
            fundId,
            watermarkType,
            ct);

        _logger.LogInformation(
            "Updated watermark pipeline={Pipeline} provider={Provider} tenant={Tenant} fund={Fund} date={Date}",
            pipelineName, providerName, tenantId ?? "*", fundId ?? "*", snapshotDate);
    }

    public async Task<string?> GetWatermarkAsync(
        string pipelineName,
        string providerName,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default)
    {
        const string sql = """
            select watermark_value
            from ai.etl_watermarks
            where pipeline_name = @pipelineName
              and provider_name = @providerName
              and tenant_id is not distinct from @tenantId
              and fund_id is not distinct from @fundId
              and watermark_type = @watermarkType
            limit 1;
            """;

        await using var connection = new NpgsqlConnection(_connectionString);
        return await connection.QueryFirstOrDefaultAsync<string>(
            new CommandDefinition(sql, new
            {
                pipelineName,
                providerName,
                tenantId = NormalizeScopeId(tenantId),
                fundId = NormalizeScopeId(fundId),
                watermarkType
            }, cancellationToken: ct));
    }

    public async Task UpsertWatermarkAsync(
        string pipelineName,
        string providerName,
        string watermarkValue,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default)
    {
        const string sql = """
            insert into ai.etl_watermarks (
                pipeline_name, provider_name, tenant_id, fund_id, watermark_type, watermark_value, updated_at
            ) values (
                @pipelineName, @providerName, @tenantId, @fundId, @watermarkType, @watermarkValue, now()
            )
            on conflict (pipeline_name, provider_name, tenant_id, fund_id, watermark_type)
            do update set
                watermark_value = excluded.watermark_value,
                updated_at = excluded.updated_at;
            """;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.ExecuteAsync(
            new CommandDefinition(sql, new
            {
                pipelineName,
                providerName,
                tenantId = NormalizeScopeId(tenantId),
                fundId = NormalizeScopeId(fundId),
                watermarkType,
                watermarkValue
            }, cancellationToken: ct));

        _logger.LogInformation(
            "Updated watermark pipeline={Pipeline} provider={Provider} tenant={Tenant} fund={Fund} type={Type} value={Value}",
            pipelineName, providerName, tenantId ?? "*", fundId ?? "*", watermarkType, watermarkValue);
    }

    private static string NormalizeScopeId(string? scopeId) =>
        string.IsNullOrEmpty(scopeId) ? string.Empty : scopeId;
}
