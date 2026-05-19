namespace SmartFund.Notification.Contracts.Events;

public sealed class ComplianceReviewCompletedEvent
{
    public Guid BreachId { get; init; }
    public Guid InvestorId { get; init; }
    public string Action { get; init; } = "approved";
    public string? Note { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}
