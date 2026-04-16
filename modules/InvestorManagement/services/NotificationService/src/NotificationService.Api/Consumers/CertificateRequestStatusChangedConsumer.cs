using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class CertificateRequestStatusChangedConsumer : IConsumer<CertificateRequestStatusChangedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;

    public CertificateRequestStatusChangedConsumer(INotificationOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    public async Task Consume(ConsumeContext<CertificateRequestStatusChangedEvent> context)
    {
        var msg = context.Message;
        var normalizedStatus = msg.Status?.Trim() ?? "Unknown";
        var correlationId = $"{msg.RequestId:N}:{normalizedStatus.ToLowerInvariant()}";

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.InvestorId.ToString(),
            Channels = [NotificationChannel.InApp, NotificationChannel.Push],
            Title = $"Certificate request {normalizedStatus.ToLowerInvariant()}",
            Body = $"Your request for fund {msg.FundId} was {normalizedStatus.ToLowerInvariant()}.",
            Category = "FundCertificate",
            Severity = normalizedStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase) ? "warning" : "info",
            SourceEvent = "fund.certificate.request.status.changed",
            SourceCorrelationId = correlationId
        }, context.CancellationToken);
    }
}
