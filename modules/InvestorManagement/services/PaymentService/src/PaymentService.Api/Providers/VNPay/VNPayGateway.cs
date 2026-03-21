using System;
using System.Threading.Tasks;
using System.Text.Json;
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
            TransactionId = request.Transaction.TransactionId,
            CheckoutUrl = mockCheckoutUrl,
            ExternalReferenceId = $"VNPAY_{Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper()}"
        });
    }

    public Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Mock VNPay Webhook");
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            string? txnRef = null;
            if (root.TryGetProperty("vnp_TxnRef", out var vnpTxnRef))
            {
                txnRef = vnpTxnRef.GetString();
            }
            else if (root.TryGetProperty("mock_vnp_TxnRef", out var mockTxnRef))
            {
                txnRef = mockTxnRef.GetString();
            }

            string? responseCode = root.TryGetProperty("vnp_ResponseCode", out var responseCodeEl)
                ? responseCodeEl.GetString()
                : "00";

            var status = responseCode == "00" ? PaymentStatus.Completed : PaymentStatus.Failed;
            Guid? internalTxId = Guid.TryParse(txnRef, out var txId) ? txId : null;

            return Task.FromResult(new PaymentWebhookResult
            {
                IsValid = true,
                Status = status,
                InternalTransactionId = internalTxId,
                ExternalReferenceId = txnRef,
                ProviderCode = responseCode,
                ProviderMessage = status == PaymentStatus.Completed ? "Success" : "Failed"
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "VNPay webhook payload parse failed");
            return Task.FromResult(new PaymentWebhookResult
            {
                IsValid = false,
                Status = PaymentStatus.Pending,
                ProviderMessage = "Invalid VNPay payload"
            });
        }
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
