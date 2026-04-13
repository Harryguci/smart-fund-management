namespace NotificationService.Api.Contracts;

public sealed record PaymentDepositConfirmedEvent
{
    public Guid TransactionId { get; init; }
    public Guid InvestorId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "VND";
    public DateTime OccurredAtUtc { get; init; }
    public string? Purpose { get; init; }
}
