using SmartFund.Audit.Contracts;

namespace SmartFund.Audit.Ingest;

public sealed class NullAuditIngestClient : IAuditIngestClient
{
    public Task RecordAsync(
        AuditRecordRequest request,
        AuditIngestMetadata? metadata = null,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
