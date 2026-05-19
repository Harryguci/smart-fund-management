using FundBalanceService.Api.Contracts;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace FundBalanceService.Api.Infrastructure;

public interface INavReportNotificationPublisher
{
    Task PublishReportPublishedAsync(NavReportDetailDto report, CancellationToken ct);
}

internal sealed class NavReportNotificationPublisher : INavReportNotificationPublisher
{
    private readonly RabbitMqPublisher _publisher;

    public NavReportNotificationPublisher(RabbitMqPublisher publisher)
    {
        _publisher = publisher;
    }

    public Task PublishReportPublishedAsync(NavReportDetailDto report, CancellationToken ct)
    {
        var payload = new NavReportPublishedEvent
        {
            ReportId = report.Id,
            FundId = report.FundId,
            FundName = report.FundName,
            ValuationDate = report.ValuationDate,
            PublishedAtUtc = report.PublishedAtUtc ?? DateTime.UtcNow
        };

        return _publisher.PublishAsync(NotificationRoutingKeys.NavReportPublished, payload, ct).AsTask();
    }
}
