using System.Text.Json;
using System.Text.Json.Serialization;
using SmartFund.Audit.Contracts;

namespace SmartFund.Audit.Contracts.Tests;

public class AuditDetailsEnvelopeTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [Fact]
    public void Build_merges_metadata_into_existing_json_object()
    {
        var details = AuditDetailsEnvelope.Build(
            """{"comment":"ok"}""",
            new AuditIngestMetadata { SourceService = "ComplianceService", CorrelationId = "corr-1" });

        Assert.Contains("comment", details, StringComparison.Ordinal);
        Assert.Contains("ComplianceService", details, StringComparison.Ordinal);
        Assert.Contains("corr-1", details, StringComparison.Ordinal);
    }

    [Fact]
    public void Enum_serializes_as_camelCase_string()
    {
        var json = JsonSerializer.Serialize(
            new AuditRecordRequest
            {
                UserId = "u",
                Action = "a",
                EntityType = AuditEntityType.Compliance,
                EntityId = "e",
            },
            Options);

        Assert.Contains("\"entityType\":\"compliance\"", json, StringComparison.Ordinal);
    }
}
