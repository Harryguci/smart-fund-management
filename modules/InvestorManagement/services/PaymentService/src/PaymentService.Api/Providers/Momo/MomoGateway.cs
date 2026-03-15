using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers.Momo;

public class MomoGateway : IPaymentGateway
{
    private readonly ILogger<MomoGateway> _logger;

    public MomoGateway(ILogger<MomoGateway> logger)
    {
        _logger = logger;
    }

    public PaymentProviderType ProviderType => PaymentProviderType.Momo;

    public Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request)
    {
        _logger.LogInformation("Creating Mock Momo Payment for Transaction {TransactionId}", request.Transaction.TransactionId);

        // Generate a fake Momo Checkout URL
        var mockCheckoutUrl = $"https://test-payment.momo.vn/v2/gateway/pay?mock_orderId={request.Transaction.TransactionId}&amount={request.Transaction.Amount}";

        return Task.FromResult(new PaymentInitializationResponse
        {
            IsSuccess = true,
            CheckoutUrl = mockCheckoutUrl,
            ExternalReferenceId = $"MOMO_{Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper()}"
        });
    }

    public Task ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Mock Momo Webhook");
        return Task.CompletedTask;
    }

    public Task<PaymentVerificationResponse> VerifyPaymentAsync(string transactionId)
    {
        _logger.LogInformation("Verifying Mock Momo Payment {TransactionId}", transactionId);
        return Task.FromResult(new PaymentVerificationResponse
        {
            IsSuccess = true,
            ExternalReferenceId = $"MOMO_VERIFIED_{transactionId}",
            Status = PaymentStatus.Completed
        });
    }
}
