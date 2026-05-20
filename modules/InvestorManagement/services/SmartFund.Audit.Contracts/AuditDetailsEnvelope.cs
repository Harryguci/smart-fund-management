using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartFund.Audit.Contracts;

/// <summary>
/// Merges producer payload with optional source/correlation metadata stored in <c>audit_logs.details</c>.
/// </summary>
public static class AuditDetailsEnvelope
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string? Build(string? existingDetails, AuditIngestMetadata? metadata)
    {
        if (metadata is null or { SourceService: null, CorrelationId: null })
            return existingDetails;

        if (string.IsNullOrWhiteSpace(existingDetails))
        {
            return JsonSerializer.Serialize(new
            {
                sourceService = metadata.SourceService,
                correlationId = metadata.CorrelationId,
            }, Options);
        }

        try
        {
            using var doc = JsonDocument.Parse(existingDetails);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return WrapRaw(existingDetails, metadata);

            var merged = new Dictionary<string, object?>();
            foreach (var prop in doc.RootElement.EnumerateObject())
                merged[prop.Name] = prop.Value.Clone();

            if (!string.IsNullOrWhiteSpace(metadata.SourceService))
                merged["sourceService"] = metadata.SourceService;
            if (!string.IsNullOrWhiteSpace(metadata.CorrelationId))
                merged["correlationId"] = metadata.CorrelationId;

            return JsonSerializer.Serialize(merged, Options);
        }
        catch (JsonException)
        {
            return WrapRaw(existingDetails, metadata);
        }
    }

    private static string WrapRaw(string raw, AuditIngestMetadata metadata) =>
        JsonSerializer.Serialize(new
        {
            payload = raw,
            sourceService = metadata.SourceService,
            correlationId = metadata.CorrelationId,
        }, Options);
}
