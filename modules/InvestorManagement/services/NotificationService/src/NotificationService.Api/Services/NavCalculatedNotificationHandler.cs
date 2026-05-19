using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Services;

public interface INavCalculatedNotificationHandler
{
    Task HandleAsync(NavCalculatedEvent message, CancellationToken cancellationToken = default);
}

public sealed class NavCalculatedNotificationHandler : INavCalculatedNotificationHandler
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public NavCalculatedNotificationHandler(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public Task HandleAsync(NavCalculatedEvent message, CancellationToken cancellationToken = default)
    {
        var fundId = message.FundId?.Trim() ?? "unknown";
        var calculationDate = message.CalculationDate.ToString("yyyy-MM-dd");
        var correlationId = $"{fundId}:{calculationDate}:{message.AsOf:O}";
        var staleWarning = message.UsedStaleQuotes ? " Some market quotes were stale." : string.Empty;
        var severity = message.UsedStaleQuotes ? "warning" : "info";

        return FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = $"NAV calculated for {fundId}",
                Body = $"NAV per share for {fundId} on {calculationDate} is {message.NavValue:n4} {message.Currency}.{staleWarning}",
                Category = "NavCalculation",
                Severity = severity,
                SourceEvent = message.EventType,
                SourceCorrelationId = correlationId,
                Variables = NotificationDeepLinkBuilder.ForNavRun(fundId, calculationDate)
            },
            cancellationToken);
    }
}
