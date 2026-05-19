using FundBalanceService.Api.Contracts;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace FundBalanceService.Api.Infrastructure;

public interface ICertificateRequestNotificationPublisher
{
    Task PublishStatusChangedAsync(AdminCertificateRequestDto request, Guid actorId, CancellationToken ct);
}

internal sealed class CertificateRequestNotificationPublisher : ICertificateRequestNotificationPublisher
{
    private readonly RabbitMqPublisher _publisher;

    public CertificateRequestNotificationPublisher(RabbitMqPublisher publisher)
    {
        _publisher = publisher;
    }

    public Task PublishStatusChangedAsync(AdminCertificateRequestDto request, Guid actorId, CancellationToken ct)
    {
        var status = request.Status.ToString();
        var payload = new CertificateRequestStatusChangedEvent
        {
            RequestId = request.RequestId,
            InvestorId = request.InvestorId,
            FundId = request.FundId,
            Status = status,
            Type = request.Type.ToString(),
            Units = request.Units,
            Amount = request.Amount,
            Currency = request.Currency,
            ReviewedBy = actorId,
            Note = request.Note,
            OccurredAtUtc = DateTime.UtcNow
        };

        var routingKey = NotificationRoutingKeys.CertificateStatusChanged(status);
        return _publisher.PublishAsync(routingKey, payload, ct).AsTask();
    }
}
