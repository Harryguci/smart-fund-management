using System;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Events;

public sealed class PaymentConfirmedEvent
{
    public Guid TransactionId { get; set; }
    public Guid InvestorId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public PaymentProviderType Provider { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
