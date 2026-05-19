using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;

namespace NotificationService.Api.Consumers;

public sealed class InvestorStatusChangedConsumer : IConsumer<InvestorStatusChangedIntegrationEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public InvestorStatusChangedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<InvestorStatusChangedIntegrationEvent> context)
    {
        var msg = context.Message;
        var correlationId = $"{msg.InvestorId:N}:{msg.NewStatus}:{msg.ChangedAt:O}";

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.UserId.ToString(),
            Channels = [NotificationChannel.InApp],
            Title = "Account status updated",
            Body = $"Your investor account status changed from {msg.OldStatus} to {msg.NewStatus}.",
            Category = "InvestorProfile",
            Severity = msg.NewStatus.Equals("Suspended", StringComparison.OrdinalIgnoreCase) ||
                       msg.NewStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase)
                ? "warning"
                : "info",
            SourceEvent = "investor.status.changed",
            SourceCorrelationId = correlationId,
            Variables = NotificationDeepLinkBuilder.ForInvestor(msg.InvestorId, msg.NewStatus.ToLowerInvariant())
        }, context.CancellationToken);

        if (msg.NewStatus.Equals("Suspended", StringComparison.OrdinalIgnoreCase) ||
            msg.NewStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
        {
            await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
                _orchestrator,
                _roleResolver,
                new SendNotificationCommand
                {
                    Channels = [NotificationChannel.InApp],
                    Title = "Investor account status changed",
                    Body = $"Investor {msg.InvestorId:D} status changed to {msg.NewStatus}.",
                    Category = "InvestorProfile",
                    Severity = "warning",
                    SourceEvent = "investor.status.changed.admin",
                    SourceCorrelationId = correlationId,
                    Variables = NotificationDeepLinkBuilder.ForInvestor(msg.InvestorId, msg.NewStatus.ToLowerInvariant())
                },
                context.CancellationToken);
        }
    }
}
