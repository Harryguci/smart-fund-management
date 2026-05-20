namespace SmartFund.Audit.Contracts;

public sealed record AuditIngestMetadata
{
    public string? SourceService { get; init; }
    public string? CorrelationId { get; init; }
}
