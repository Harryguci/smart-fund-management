using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PayOS;
using PayOS.Models.V2.PaymentRequests;
using PayOS.Models.Webhooks;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers.PayOS;

public sealed class PayOsGateway : IPaymentGateway
{
    private readonly ILogger<PayOsGateway> _logger;
    private readonly PayOsOptions _options;

    public PayOsGateway(ILogger<PayOsGateway> logger, IOptions<PayOsOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public PaymentProviderType ProviderType => PaymentProviderType.PayOS;

    public bool UseMockMode => !_options.IsConfigured;

    public async Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request)
    {
        var transaction = request.Transaction;
        var orderCode = transaction.PayOsOrderCode ?? PayOsOrderCodeGenerator.FromTransactionId(transaction.TransactionId);
        var transferReference = transaction.TransferReference
            ?? $"SF-{transaction.TransactionId.ToString("N")[..8].ToUpperInvariant()}";
        var amount = (int)Math.Round(transaction.Amount, MidpointRounding.AwayFromZero);
        var returnUrl = AppendTransactionId(request.ReturnUrl ?? _options.ReturnUrl, transaction.TransactionId);
        var cancelUrl = AppendTransactionId(request.CancelUrl ?? _options.CancelUrl, transaction.TransactionId);
        var isCheckoutFlow = string.Equals(request.DepositFlow, "checkout", StringComparison.OrdinalIgnoreCase);

        if (UseMockMode)
        {
            _logger.LogInformation(
                "PayOS mock payment for transaction {TransactionId}, flow {Flow}",
                transaction.TransactionId,
                request.DepositFlow);

            var mockCheckout = $"{returnUrl}&mock=1";
            var mockProviderData = new
            {
                orderCode,
                transferContent = transferReference,
                qrCode = $"https://img.vietqr.io/image/bidv-0000000000-print.png?amount={amount}&addInfo={Uri.EscapeDataString(transferReference)}",
                bankId = "bidv",
                bankName = "Mock Bank",
                accountNumber = "0000000000",
                accountName = "SMARTFUND MOCK",
                amount,
                currency = transaction.Currency
            };

            return new PaymentInitializationResponse
            {
                IsSuccess = true,
                TransactionId = transaction.TransactionId,
                ExternalReferenceId = orderCode.ToString(CultureInfo.InvariantCulture),
                CheckoutUrl = isCheckoutFlow ? mockCheckout : null,
                ProviderData = mockProviderData
            };
        }

        try
        {
            using var client = CreateClient();
            var paymentRequest = new CreatePaymentLinkRequest
            {
                OrderCode = orderCode,
                Amount = amount,
                Description = transferReference,
                ReturnUrl = returnUrl,
                CancelUrl = cancelUrl
            };

            var result = await client.PaymentRequests.CreateAsync(paymentRequest);

            var providerData = new
            {
                orderCode,
                transferContent = transferReference,
                qrCode = result.QrCode,
                checkoutUrl = result.CheckoutUrl,
                paymentLinkId = result.PaymentLinkId,
                accountNumber = result.AccountNumber,
                accountName = result.AccountName,
                bin = result.Bin,
                amount,
                currency = transaction.Currency
            };

            return new PaymentInitializationResponse
            {
                IsSuccess = true,
                TransactionId = transaction.TransactionId,
                ExternalReferenceId = orderCode.ToString(CultureInfo.InvariantCulture),
                CheckoutUrl = isCheckoutFlow ? result.CheckoutUrl : null,
                ProviderData = providerData
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayOS create payment failed for {TransactionId}", transaction.TransactionId);
            return new PaymentInitializationResponse
            {
                IsSuccess = false,
                TransactionId = transaction.TransactionId,
                ErrorMessage = "PayOS payment initialization failed."
            };
        }
    }

    public Task<PaymentVerificationResponse> VerifyPaymentAsync(string transactionId)
    {
        return Task.FromResult(new PaymentVerificationResponse
        {
            IsSuccess = true,
            Status = PaymentStatus.Pending
        });
    }

    /// <summary>
    /// Polls PayOS for payment-link status (used when return URL fires before webhook).
    /// </summary>
    public async Task<PaymentWebhookResult?> TryResolveStatusFromProviderAsync(Models.PaymentTransaction transaction)
    {
        if (UseMockMode || !transaction.PayOsOrderCode.HasValue)
        {
            return null;
        }

        try
        {
            using var client = CreateClient();
            var link = await client.PaymentRequests.GetAsync(transaction.PayOsOrderCode.Value);

            if (!IsPaidStatus(link.Status))
            {
                _logger.LogDebug(
                    "PayOS order {OrderCode} status {Status} for {TransactionId}",
                    transaction.PayOsOrderCode,
                    link.Status,
                    transaction.TransactionId);
                return null;
            }

            return new PaymentWebhookResult
            {
                IsValid = true,
                Status = PaymentStatus.Completed,
                PayOsOrderCode = transaction.PayOsOrderCode,
                ExternalReferenceId = transaction.PayOsOrderCode.Value.ToString(CultureInfo.InvariantCulture),
                Amount = transaction.Amount,
                ProviderCode = "00",
                ProviderMessage = "Synced from PayOS payment link",
                OccurredAtUtc = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "PayOS status sync failed for transaction {TransactionId}",
                transaction.TransactionId);
            return null;
        }
    }

    private static bool IsPaidStatus(PaymentLinkStatus status)
    {
        if (status == PaymentLinkStatus.Paid)
        {
            return true;
        }

        var text = status.ToString();
        return string.Equals(text, "PAID", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signature)
    {
        if (UseMockMode)
        {
            return ProcessMockWebhook(payload);
        }

        try
        {
            using var client = CreateClient();
            var normalizedPayload = PayOsWebhookPayloadNormalizer.Normalize(payload);
            if (string.IsNullOrWhiteSpace(normalizedPayload))
            {
                return Invalid("Empty webhook payload");
            }

            var webhook = JsonSerializer.Deserialize<Webhook>(normalizedPayload, JsonOptions);
            if (webhook is null)
            {
                return Invalid("Empty webhook payload");
            }

            var verified = await client.Webhooks.VerifyAsync(webhook);
            var isSuccess = string.Equals(verified.Code, "00", StringComparison.Ordinal);
            var status = isSuccess ? PaymentStatus.Completed : PaymentStatus.Failed;
            return new PaymentWebhookResult
            {
                IsValid = true,
                Status = status,
                PayOsOrderCode = verified.OrderCode,
                ExternalReferenceId = verified.OrderCode.ToString(CultureInfo.InvariantCulture),
                Amount = verified.Amount,
                ProviderCode = verified.Code,
                ProviderMessage = verified.Description,
                OccurredAtUtc = DateTime.UtcNow
            };
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(
                ex,
                "PayOS webhook JSON parse failed. Payload prefix: {PayloadPrefix}",
                TruncateForLog(payload, 120));
            return Invalid("Invalid webhook JSON");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PayOS webhook processing failed");
            return Invalid(ex.Message);
        }
    }

    private PayOSClient CreateClient() =>
        new(new global::PayOS.PayOSOptions
        {
            ClientId = _options.ClientId,
            ApiKey = _options.ApiKey,
            ChecksumKey = _options.ChecksumKey
        });

    private PaymentWebhookResult ProcessMockWebhook(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            long? orderCode = null;
            if (root.TryGetProperty("data", out var data) && data.TryGetProperty("orderCode", out var orderCodeEl))
            {
                orderCode = orderCodeEl.GetInt64();
            }
            else if (root.TryGetProperty("orderCode", out var directOrderCode))
            {
                orderCode = directOrderCode.GetInt64();
            }

            decimal? amount = null;
            if (root.TryGetProperty("data", out var dataAmount) && dataAmount.TryGetProperty("amount", out var amountEl))
            {
                amount = amountEl.GetDecimal();
            }

            var success = true;
            if (root.TryGetProperty("success", out var successEl))
            {
                success = successEl.GetBoolean();
            }

            Guid? internalId = null;
            if (root.TryGetProperty("transactionId", out var txEl) && Guid.TryParse(txEl.GetString(), out var txId))
            {
                internalId = txId;
            }

            return new PaymentWebhookResult
            {
                IsValid = true,
                Status = success ? PaymentStatus.Completed : PaymentStatus.Failed,
                PayOsOrderCode = orderCode,
                ExternalReferenceId = orderCode?.ToString(CultureInfo.InvariantCulture),
                InternalTransactionId = internalId,
                Amount = amount,
                OccurredAtUtc = DateTime.UtcNow,
                ProviderMessage = "Mock webhook processed"
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Mock PayOS webhook parse failed");
            return Invalid("Invalid mock webhook payload");
        }
    }

    private static PaymentWebhookResult Invalid(string message) =>
        new()
        {
            IsValid = false,
            Status = PaymentStatus.Pending,
            ProviderMessage = message
        };

    private static string AppendTransactionId(string url, Guid transactionId)
    {
        var separator = url.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return $"{url}{separator}transactionId={transactionId}";
    }

    private static string TruncateForLog(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength] + "...";
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };
}
