namespace SmartFund.Notification.Contracts.Events;

public sealed class CertificateRequestStatusChangedEvent
{
    public Guid RequestId { get; init; }
    public Guid InvestorId { get; init; }
    public string FundId { get; init; } = "default-fund";
    public string Status { get; init; } = "Submitted";
    public string Type { get; init; } = "Issuance";
    public decimal Units { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "VND";
    public Guid ReviewedBy { get; init; }
    public string? Note { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}
