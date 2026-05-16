using System;
using System.Threading.Tasks;
using PaymentService.Api.Models;

namespace PaymentService.Api.Interfaces;

public class PaymentInitializationRequest
{
    public PaymentTransaction Transaction { get; set; } = null!;
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? DepositFlow { get; set; }
}

public class PaymentInitializationResponse
{
    public bool IsSuccess { get; set; }
    public Guid TransactionId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CheckoutUrl { get; set; }
    public string? ExternalReferenceId { get; set; }
    // Information for bank transfer
    public object? ProviderData { get; set; }
}

public class PaymentVerificationResponse
{
    public bool IsSuccess { get; set; }
    public string? ExternalReferenceId { get; set; }
    public Models.Enums.PaymentStatus Status { get; set; }
}

public class PaymentWebhookResult
{
    public bool IsValid { get; set; }
    public Models.Enums.PaymentStatus Status { get; set; } = Models.Enums.PaymentStatus.Pending;
    public string? ExternalReferenceId { get; set; }
    public Guid? InternalTransactionId { get; set; }
    public long? PayOsOrderCode { get; set; }
    public decimal? Amount { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? ProviderCode { get; set; }
    public string? ProviderMessage { get; set; }
}

public interface IPaymentGateway
{
    Models.Enums.PaymentProviderType ProviderType { get; }
    
    Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request);
    
    Task<PaymentVerificationResponse> VerifyPaymentAsync(string transactionId);
    
    Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signature);
}
