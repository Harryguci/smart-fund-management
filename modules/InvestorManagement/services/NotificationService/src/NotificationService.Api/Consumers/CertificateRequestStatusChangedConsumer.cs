using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class CertificateRequestStatusChangedConsumer : IConsumer<CertificateRequestStatusChangedEvent>
{
    private readonly INotificationIngestionService _ingestion;

    public CertificateRequestStatusChangedConsumer(INotificationIngestionService ingestion)
    {
        _ingestion = ingestion;
    }

    public async Task Consume(ConsumeContext<CertificateRequestStatusChangedEvent> context)
    {
        var msg = context.Message;
        var occurredAt = msg.OccurredAtUtc == default ? DateTime.UtcNow : msg.OccurredAtUtc;
        var occurredAtOffset = new DateTimeOffset(DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc));
        var normalizedStatus = msg.Status?.Trim() ?? "Unknown";
        var correlationId = $"{msg.RequestId:N}:{normalizedStatus.ToLowerInvariant()}";

        await _ingestion.StoreForUserAsync(
            msg.InvestorId,
            title: $"Certificate request {normalizedStatus.ToLowerInvariant()}",
            body: $"Your request for fund {msg.FundId} was {normalizedStatus.ToLowerInvariant()}.",
            category: "FundCertificate",
            severity: normalizedStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase) ? "warning" : "info",
            sourceEvent: "fund.certificate.request.status.changed",
            sourceCorrelationId: correlationId,
            createdAt: occurredAtOffset,
            context.CancellationToken);
    }
}
