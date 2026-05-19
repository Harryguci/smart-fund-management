namespace SmartFund.Notification.Contracts.Events;

public sealed class NavReportPublishedEvent
{
    public Guid ReportId { get; init; }
    public string FundId { get; init; } = default!;
    public string FundName { get; init; } = default!;
    public DateTime ValuationDate { get; init; }
    public DateTime PublishedAtUtc { get; init; }
}
