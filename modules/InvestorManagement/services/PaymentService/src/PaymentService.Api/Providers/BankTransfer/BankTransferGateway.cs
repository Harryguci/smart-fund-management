using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers.BankTransfer;

public class BankTransferGateway : IPaymentGateway
{
    private readonly ILogger<BankTransferGateway> _logger;
    private readonly IConfiguration _configuration;

    public BankTransferGateway(ILogger<BankTransferGateway> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public PaymentProviderType ProviderType => PaymentProviderType.ManualBankTransfer;

    public Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request)
    {
        _logger.LogInformation("Initiating Bank Transfer payment for transaction {TransactionId}", request.Transaction.TransactionId);

        var bankSection = _configuration.GetSection("PaymentProviders:BankTransfer");
        var bankId = bankSection["BankId"] ?? "bidv";
        var bankName = bankSection["BankName"] ?? "BIDV";
        var accountName = bankSection["AccountName"] ?? "SMARTFUND GLOBAL";
        var accountNumber = bankSection["AccountNumber"] ?? "1234567890";
        var transferContent = $"SF {request.Transaction.TransactionId.ToString().Substring(0, 8).ToUpper()}";

        var providerData = new
        {
            BankId = bankId,
            BankName = bankName,
            AccountName = accountName,
            AccountNumber = accountNumber,
            TransferContent = transferContent,
            Amount = request.Transaction.Amount,
            Currency = request.Transaction.Currency
        };

        return Task.FromResult(new PaymentInitializationResponse
        {
            IsSuccess = true,
            TransactionId = request.Transaction.TransactionId,
            ProviderData = providerData,
            ExternalReferenceId = null // Manual transfers usually don't have an external ID right away
        });
    }

    public Task<PaymentVerificationResponse> VerifyPaymentAsync(string transactionId)
    {
        // For manual bank transfers, verification might involve calling a banking open API
        _logger.LogInformation("Verifying Bank Transfer payment for transaction {TransactionId}", transactionId);

        return Task.FromResult(new PaymentVerificationResponse
        {
            IsSuccess = true,
            Status = PaymentStatus.Pending // Manual transfers remain pending until webhook/manual verification
        });
    }

    public Task<PaymentWebhookResult> ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Bank webhook");
        return Task.FromResult(new PaymentWebhookResult
        {
            IsValid = true,
            Status = PaymentStatus.Pending
        });
    }
}
