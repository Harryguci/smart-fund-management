using System.Text.Json;
using ComplianceService.Api.Contracts;
using SmartFund.Audit.Contracts;
using SmartFund.Audit.Ingest;

namespace ComplianceService.Api.Infrastructure;

public interface IComplianceAuditRecorder
{
    Task RecordBreachActionAsync(
        Guid breachId,
        ComplianceActionRequestDto request,
        string actorUserId,
        string? actorUserName,
        string? correlationId,
        CancellationToken cancellationToken);
}

public sealed class ComplianceAuditRecorder(IAuditIngestClient ingest) : IComplianceAuditRecorder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public Task RecordBreachActionAsync(
        Guid breachId,
        ComplianceActionRequestDto request,
        string actorUserId,
        string? actorUserName,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var details = JsonSerializer.Serialize(new { request.Comment }, JsonOptions);

        var record = new AuditRecordRequest
        {
            UserId = actorUserId,
            UserName = actorUserName,
            Action = $"ComplianceBreach.{request.Action}",
            EntityType = AuditEntityType.Compliance,
            EntityId = breachId.ToString("D"),
            Details = details,
            Result = "Success",
        };

        var metadata = new AuditIngestMetadata
        {
            SourceService = "ComplianceService",
            CorrelationId = correlationId,
        };

        return ingest.RecordAsync(record, metadata, cancellationToken);
    }
}
