using System;
using System.Text.Json.Serialization;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Events;

public sealed class PaymentConfirmedEvent
{
    public Guid TransactionId { get; set; }
    public Guid InvestorId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PaymentProviderType Provider { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PaymentMethod Method { get; set; }
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>Optional fund context for downstream subscription flows (internal registry).</summary>
    public string? FundId { get; set; }

    /// <summary>Optional purpose label, e.g. WalletTopUp or SubscriptionIntent.</summary>
    public string? Purpose { get; set; }

    /// <summary>Deposit sub-flow for channel labeling, e.g. vietqr or checkout.</summary>
    public string? DepositFlow { get; set; }
}
