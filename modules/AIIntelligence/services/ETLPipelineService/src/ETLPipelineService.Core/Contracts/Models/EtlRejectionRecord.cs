namespace ETLPipelineService.Core.Contracts.Models;

public record EtlRejectionRecord
{
    public string PipelineName { get; init; } = string.Empty;
    public string SourceName { get; init; } = string.Empty;
    public string? TenantId { get; init; }
    public string? FundId { get; init; }
    public string SourceEntity { get; init; } = string.Empty;
    public string? SourceKey { get; init; }
    public string ReasonCode { get; init; } = string.Empty;
    public string ReasonMessage { get; init; } = string.Empty;
    public string? PayloadJson { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
