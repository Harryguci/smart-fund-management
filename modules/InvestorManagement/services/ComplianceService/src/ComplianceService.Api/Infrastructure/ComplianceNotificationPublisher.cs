using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace ComplianceService.Api.Infrastructure;

internal interface IComplianceNotificationPublisher
{
    Task PublishReviewCompletedAsync(
        Guid breachId,
        string action,
        string? note,
        CancellationToken ct);
}

internal sealed class ComplianceNotificationPublisher : IComplianceNotificationPublisher
{
    private readonly RabbitMqPublisher _publisher;

    public ComplianceNotificationPublisher(RabbitMqPublisher publisher)
    {
        _publisher = publisher;
    }

    public Task PublishReviewCompletedAsync(
        Guid breachId,
        string action,
        string? note,
        CancellationToken ct)
    {
        var payload = new ComplianceReviewCompletedEvent
        {
            BreachId = breachId,
            InvestorId = Guid.Empty,
            Action = action,
            Note = note,
            OccurredAtUtc = DateTime.UtcNow
        };

        return _publisher.PublishAsync(NotificationRoutingKeys.ComplianceReviewCompleted, payload, ct).AsTask();
    }
}
