using System;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Models;

public class PaymentTransaction
{
    public Guid TransactionId { get; set; }
    public Guid InvestorId { get; set; }
    public Guid? BankAccountId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public PaymentStatus Status { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentProviderType Provider { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime InitiatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int RetryCount { get; set; }
    public string? ExternalTransactionId { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public string? EvidenceReference { get; set; }
    public long? PayOsOrderCode { get; set; }
    public string? TransferReference { get; set; }
    public string? DepositFlow { get; set; }
    public bool RequiresManualReview { get; set; }
    public DateTime? WebhookReceivedAt { get; set; }
    public string? ProviderRawStatus { get; set; }
}
