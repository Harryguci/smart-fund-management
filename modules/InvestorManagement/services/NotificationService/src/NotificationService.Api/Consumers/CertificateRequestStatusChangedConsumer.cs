using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class CertificateRequestStatusChangedConsumer : IConsumer<CertificateRequestStatusChangedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public CertificateRequestStatusChangedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<CertificateRequestStatusChangedEvent> context)
    {
        var msg = context.Message;
        var normalizedStatus = msg.Status?.Trim() ?? "Unknown";
        var correlationId = $"{msg.RequestId:N}:{normalizedStatus.ToLowerInvariant()}";

        if (normalizedStatus.Equals("Submitted", StringComparison.OrdinalIgnoreCase))
        {
            var typeLabel = msg.Type?.Trim() ?? "Issuance";
            await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
                _orchestrator,
                _roleResolver,
                new SendNotificationCommand
                {
                    Channels = [NotificationChannel.InApp],
                    Title = "New certificate request pending review",
                    Body = $"Investor submitted a {typeLabel.ToLowerInvariant()} request for fund {msg.FundId} ({msg.Units:n4} units, {msg.Amount:n0} {msg.Currency}).",
                    Category = "FundCertificate",
                    Severity = "info",
                    SourceEvent = "fund.certificate.request.status.changed",
                    SourceCorrelationId = correlationId,
                    Variables = NotificationDeepLinkBuilder.ForCertificateRequest(msg.RequestId, "pending_review")
                },
                context.CancellationToken);
            return;
        }

        var severity = normalizedStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase) ? "warning" : "info";
        var noteSuffix = string.IsNullOrWhiteSpace(msg.Note) ? "" : $" Note: {msg.Note.Trim()}";

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.InvestorId.ToString(),
            Channels = [NotificationChannel.InApp],
            Title = $"Certificate request {normalizedStatus.ToLowerInvariant()}",
            Body = $"Your {msg.Type?.ToLowerInvariant() ?? "certificate"} request for fund {msg.FundId} was {normalizedStatus.ToLowerInvariant()}.{noteSuffix}",
            Category = "FundCertificate",
            Severity = severity,
            SourceEvent = "fund.certificate.request.status.changed",
            SourceCorrelationId = correlationId,
            Variables = NotificationDeepLinkBuilder.ForCertificateRequest(msg.RequestId, normalizedStatus.ToLowerInvariant())
        }, context.CancellationToken);
    }
}
