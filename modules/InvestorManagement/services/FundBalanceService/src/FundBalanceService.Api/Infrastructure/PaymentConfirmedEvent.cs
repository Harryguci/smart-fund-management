using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Infrastructure;

internal enum PaymentProviderType
{
    Stripe,
    VNPay,
    ManualBankTransfer,
    Momo,
    PayOS
}

internal enum PaymentMethod
{
    CreditCard,
    BankTransfer,
    EWallet
}

internal sealed class PaymentConfirmedEvent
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

    public string? FundId { get; set; }

    public string? Purpose { get; set; }

    public string? DepositFlow { get; set; }
}
