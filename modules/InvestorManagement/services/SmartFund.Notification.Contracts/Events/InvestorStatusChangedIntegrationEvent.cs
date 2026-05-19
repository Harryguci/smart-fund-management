namespace SmartFund.Notification.Contracts.Events;

public sealed class InvestorStatusChangedIntegrationEvent
{
    public Guid InvestorId { get; init; }
    public Guid? UserId { get; init; }
    public string OldStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
}
