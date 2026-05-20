namespace SmartFund.Audit.Contracts;

public static class AuditIngestConstants
{
    public const string InternalAuditHeaderName = "X-Internal-Audit-Key";
    public const string CorrelationIdHeaderName = "X-Correlation-Id";
    public const string InternalAuditLogPath = "api/internal/audit/log";
}
