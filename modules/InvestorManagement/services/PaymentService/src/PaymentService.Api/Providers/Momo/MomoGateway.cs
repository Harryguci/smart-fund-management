using System;
using System.Threading.Tasks;
using System.Text.Json;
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
            TransactionId = request.Transaction.TransactionId,
            CheckoutUrl = mockCheckoutUrl,
            ExternalReferenceId = $"MOMO_{Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper()}"
        });
    }

    public Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Mock Momo Webhook");
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            string? orderId = null;
            if (root.TryGetProperty("orderId", out var orderIdEl))
            {
                orderId = orderIdEl.GetString();
            }
            else if (root.TryGetProperty("mock_orderId", out var mockOrderIdEl))
            {
                orderId = mockOrderIdEl.GetString();
            }

            string? resultCode = root.TryGetProperty("resultCode", out var resultCodeEl)
                ? resultCodeEl.ToString()
                : "0";

            var status = resultCode == "0" ? PaymentStatus.Completed : PaymentStatus.Failed;
            Guid? internalTxId = Guid.TryParse(orderId, out var txId) ? txId : null;

            return Task.FromResult(new PaymentWebhookResult
            {
                IsValid = true,
                Status = status,
                InternalTransactionId = internalTxId,
                ExternalReferenceId = orderId,
                ProviderCode = resultCode,
                ProviderMessage = status == PaymentStatus.Completed ? "Success" : "Failed"
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Momo webhook payload parse failed");
            return Task.FromResult(new PaymentWebhookResult
            {
                IsValid = false,
                Status = PaymentStatus.Pending,
                ProviderMessage = "Invalid Momo payload"
            });
        }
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
