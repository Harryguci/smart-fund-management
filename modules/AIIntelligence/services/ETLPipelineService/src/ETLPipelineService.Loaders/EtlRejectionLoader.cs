using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public sealed class EtlRejectionLoader : ILoader<EtlRejectionRecord>
{
    private readonly string _connectionString;
    private readonly ILogger<EtlRejectionLoader> _logger;

    public EtlRejectionLoader(IConfiguration configuration, ILogger<EtlRejectionLoader> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        _logger = logger;
    }

    public async Task LoadAsync(EtlRejectionRecord data, CancellationToken ct = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = """
            insert into ai.etl_rejections (
                pipeline_name,
                source_name,
                tenant_id,
                fund_id,
                source_entity,
                source_key,
                reason_code,
                reason_message,
                payload,
                created_at
            ) values (
                @PipelineName,
                @SourceName,
                @TenantId,
                @FundId,
                @SourceEntity,
                @SourceKey,
                @ReasonCode,
                @ReasonMessage,
                @PayloadJson::jsonb,
                @CreatedAt
            );
            """;

        await connection.ExecuteAsync(sql, data);
        _logger.LogWarning(
            "Rejected ETL record pipeline={Pipeline} source={Source} fund={FundId} reason={ReasonCode}",
            data.PipelineName,
            data.SourceName,
            data.FundId ?? "*",
            data.ReasonCode);
    }
}
