using MassTransit;
using Microsoft.Extensions.Options;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class NavReportPublishedConsumer : IConsumer<NavReportPublishedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly BroadcastOptions _broadcastOptions;
    private readonly ILogger<NavReportPublishedConsumer> _logger;

    public NavReportPublishedConsumer(
        INotificationOrchestrator orchestrator,
        IOptions<BroadcastOptions> broadcastOptions,
        ILogger<NavReportPublishedConsumer> logger)
    {
        _orchestrator = orchestrator;
        _broadcastOptions = broadcastOptions.Value;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<NavReportPublishedEvent> context)
    {
        var msg = context.Message;
        var correlationId = msg.ReportId.ToString("N");
        var investorRoles = _broadcastOptions.AllUserRoles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];

        if (investorRoles.Length == 0)
        {
            _logger.LogWarning("Broadcast:AllUserRoles is empty; skipping NAV report investor notifications.");
            return;
        }

        var variables = new Dictionary<string, string>
        {
            [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeNavReport,
            [NotificationDeepLinkVariables.TargetId] = msg.ReportId.ToString("D"),
            [NotificationDeepLinkVariables.FundId] = msg.FundId,
            [NotificationDeepLinkVariables.ActionContext] = "published"
        };

        foreach (var role in investorRoles)
        {
            await _orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channels = [NotificationChannel.InApp],
                Title = $"New fund report: {msg.FundName}",
                Body = $"A NAV report for {msg.FundName} (valuation {msg.ValuationDate:yyyy-MM-dd}) has been published.",
                Category = "NavReport",
                Severity = "info",
                SourceEvent = "fund.nav.report.published",
                SourceCorrelationId = correlationId,
                Variables = variables
            }, context.CancellationToken);
        }
    }
}
