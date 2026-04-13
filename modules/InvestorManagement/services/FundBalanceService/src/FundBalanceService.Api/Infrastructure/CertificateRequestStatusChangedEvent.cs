namespace FundBalanceService.Api.Infrastructure;

public sealed class CertificateRequestStatusChangedEvent
{
    public Guid RequestId { get; init; }
    public Guid InvestorId { get; init; }
    public string FundId { get; init; } = "default-fund";
    public string Status { get; init; } = "Submitted";
    public Guid ReviewedBy { get; init; }
    public string? Note { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}
