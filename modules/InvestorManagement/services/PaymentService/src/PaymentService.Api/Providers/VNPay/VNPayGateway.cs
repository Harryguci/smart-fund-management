using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers.VNPay;

public class VNPayGateway : IPaymentGateway
{
    private readonly ILogger<VNPayGateway> _logger;

    public VNPayGateway(ILogger<VNPayGateway> logger)
    {
        _logger = logger;
    }

    public PaymentProviderType ProviderType => PaymentProviderType.VNPay;

    public Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request)
    {
        _logger.LogInformation("Creating Mock VNPay Payment for Transaction {TransactionId}", request.Transaction.TransactionId);

        // Generate a fake VNPay Checkout URL
        var mockCheckoutUrl = $"https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?mock_vnp_TxnRef={request.Transaction.TransactionId}&vnp_Amount={(long)(request.Transaction.Amount * 100)}";

        return Task.FromResult(new PaymentInitializationResponse
        {
            IsSuccess = true,
            CheckoutUrl = mockCheckoutUrl,
            ExternalReferenceId = $"VNPAY_{Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper()}"
        });
    }

    public Task ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Mock VNPay Webhook");
        return Task.CompletedTask;
    }

    public Task<PaymentVerificationResponse> VerifyPaymentAsync(string transactionId)
    {
        _logger.LogInformation("Verifying Mock VNPay Payment {TransactionId}", transactionId);
        return Task.FromResult(new PaymentVerificationResponse
        {
            IsSuccess = true,
            ExternalReferenceId = $"VNPAY_VERIFIED_{transactionId}",
            Status = PaymentStatus.Completed
        });
    }
}
