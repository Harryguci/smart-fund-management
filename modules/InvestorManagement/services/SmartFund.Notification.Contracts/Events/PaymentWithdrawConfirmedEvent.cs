namespace SmartFund.Notification.Contracts.Events;

public sealed class PaymentWithdrawConfirmedEvent
{
    public Guid TransactionId { get; init; }
    public Guid InvestorId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "VND";
    public DateTime ConfirmedAtUtc { get; init; }
}
