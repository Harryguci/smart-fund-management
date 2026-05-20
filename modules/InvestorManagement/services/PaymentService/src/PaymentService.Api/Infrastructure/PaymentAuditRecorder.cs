using System.Text.Json;
using PaymentService.Api.Events;
using PaymentService.Api.Models;
using SmartFund.Audit.Contracts;
using SmartFund.Audit.Ingest;

namespace PaymentService.Api.Infrastructure;

public interface IPaymentAuditRecorder
{
    Task RecordDepositConfirmedAsync(
        PaymentTransaction transaction,
        PaymentConfirmedEvent confirmedEvent,
        CancellationToken cancellationToken = default);
}

public sealed class PaymentAuditRecorder(IAuditIngestClient ingest) : IPaymentAuditRecorder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public Task RecordDepositConfirmedAsync(
        PaymentTransaction transaction,
        PaymentConfirmedEvent confirmedEvent,
        CancellationToken cancellationToken = default)
    {
        var userId = transaction.InvestorId == Guid.Empty
            ? "system"
            : transaction.InvestorId.ToString("D");

        var details = JsonSerializer.Serialize(new
        {
            confirmedEvent.TransactionId,
            confirmedEvent.InvestorId,
            confirmedEvent.Amount,
            confirmedEvent.Currency,
            confirmedEvent.Provider,
            confirmedEvent.Method,
            confirmedEvent.OccurredAtUtc,
            confirmedEvent.FundId,
            confirmedEvent.Purpose,
            confirmedEvent.DepositFlow,
        }, JsonOptions);

        var record = new AuditRecordRequest
        {
            UserId = userId,
            Action = "Payment.DepositConfirmed",
            EntityType = AuditEntityType.Transaction,
            EntityId = transaction.TransactionId.ToString("D"),
            Details = details,
            Result = "Success",
            Timestamp = confirmedEvent.OccurredAtUtc,
        };

        var metadata = new AuditIngestMetadata
        {
            SourceService = "PaymentService",
        };

        return ingest.RecordAsync(record, metadata, cancellationToken);
    }
}
