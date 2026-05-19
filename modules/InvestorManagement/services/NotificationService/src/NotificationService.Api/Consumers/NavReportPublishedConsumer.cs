using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class NavReportPublishedConsumer : IConsumer<NavReportPublishedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public NavReportPublishedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<NavReportPublishedEvent> context)
    {
        var msg = context.Message;
        var correlationId = msg.ReportId.ToString("N");

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = $"NAV report published: {msg.FundName}",
                Body = $"NAV report for {msg.FundId} (valuation {msg.ValuationDate:yyyy-MM-dd}) is now published.",
                Category = "NavReport",
                Severity = "info",
                SourceEvent = "fund.nav.report.published",
                SourceCorrelationId = correlationId,
                Variables = new Dictionary<string, string>
                {
                    [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeNavReport,
                    [NotificationDeepLinkVariables.TargetId] = msg.ReportId.ToString("D"),
                    [NotificationDeepLinkVariables.FundId] = msg.FundId,
                    [NotificationDeepLinkVariables.ActionContext] = "published"
                }
            },
            context.CancellationToken);
    }
}
