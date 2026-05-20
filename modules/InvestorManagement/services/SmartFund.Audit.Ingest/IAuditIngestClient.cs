using SmartFund.Audit.Contracts;

namespace SmartFund.Audit.Ingest;

public interface IAuditIngestClient
{
    Task RecordAsync(
        AuditRecordRequest request,
        AuditIngestMetadata? metadata = null,
        CancellationToken cancellationToken = default);
}
