using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public sealed class NarrativeDocumentLoader : ILoader<NarrativeDocument>
{
    private readonly string _connectionString;
    private readonly ILoader<EtlRejectionRecord> _rejectionLoader;
    private readonly ILogger<NarrativeDocumentLoader> _logger;

    public NarrativeDocumentLoader(
        IConfiguration configuration,
        ILoader<EtlRejectionRecord> rejectionLoader,
        ILogger<NarrativeDocumentLoader> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        _rejectionLoader = rejectionLoader;
        _logger = logger;
    }

    public async Task LoadAsync(NarrativeDocument data, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(data.DocumentKey) || string.IsNullOrWhiteSpace(data.TenantId) || string.IsNullOrWhiteSpace(data.FundId))
        {
            await _rejectionLoader.LoadAsync(new EtlRejectionRecord
            {
                PipelineName = "narrative-docs",
                SourceName = data.Source.SourceSystem,
                TenantId = data.TenantId,
                FundId = data.FundId,
                SourceEntity = data.Source.SourceEntity,
                SourceKey = data.DocumentKey,
                ReasonCode = "missing_required_field",
                ReasonMessage = "DocumentKey, TenantId, and FundId are required.",
                PayloadJson = System.Text.Json.JsonSerializer.Serialize(data),
                CreatedAt = DateTime.UtcNow
            }, ct);
            return;
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = """
            insert into ai.narrative_documents (
                document_key,
                tenant_id,
                fund_id,
                document_type,
                title,
                summary_text,
                body,
                language,
                tags,
                published_at,
                effective_from,
                effective_to,
                source_metadata,
                processed_at
            ) values (
                @DocumentKey,
                @TenantId,
                @FundId,
                @DocumentType,
                @Title,
                @SummaryText,
                @Body,
                @Language,
                @Tags,
                @PublishedAt,
                @EffectiveFrom,
                @EffectiveTo,
                @SourceMetadata::jsonb,
                @ProcessedAt
            )
            on conflict (document_key) do update set
                tenant_id = excluded.tenant_id,
                fund_id = excluded.fund_id,
                document_type = excluded.document_type,
                title = excluded.title,
                summary_text = excluded.summary_text,
                body = excluded.body,
                language = excluded.language,
                tags = excluded.tags,
                published_at = excluded.published_at,
                effective_from = excluded.effective_from,
                effective_to = excluded.effective_to,
                source_metadata = excluded.source_metadata,
                processed_at = excluded.processed_at;
            """;

        var affected = await connection.ExecuteAsync(sql, new
        {
            data.DocumentKey,
            data.TenantId,
            data.FundId,
            data.DocumentType,
            data.Title,
            data.SummaryText,
            data.Body,
            data.Language,
            data.Tags,
            data.PublishedAt,
            data.EffectiveFrom,
            data.EffectiveTo,
            SourceMetadata = System.Text.Json.JsonSerializer.Serialize(data.Source),
            data.ProcessedAt
        });

        if (affected > 0)
        {
            _logger.LogDebug("Saved narrative document {DocumentKey}", data.DocumentKey);
        }
    }
}
