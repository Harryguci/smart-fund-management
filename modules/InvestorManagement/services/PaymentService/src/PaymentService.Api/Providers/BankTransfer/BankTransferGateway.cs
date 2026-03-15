using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Providers.BankTransfer;

public class BankTransferGateway : IPaymentGateway
{
    private readonly ILogger<BankTransferGateway> _logger;

    public BankTransferGateway(ILogger<BankTransferGateway> logger)
    {
        _logger = logger;
    }

    public PaymentProviderType ProviderType => PaymentProviderType.ManualBankTransfer;

    public Task<PaymentInitializationResponse> CreatePaymentAsync(PaymentInitializationRequest request)
    {
        _logger.LogInformation("Initiating Bank Transfer payment for transaction {TransactionId}", request.Transaction.TransactionId);

        // Return virtual account details or instructions for manual transfer
        var providerData = new
        {
            BankName = "Mock Commercial Bank",
            AccountName = "SmartFund Investment",
            AccountNumber = $"VA{request.Transaction.InvestorId.ToString().Substring(0, 8).ToUpper()}",
            TransferContent = $"SF {request.Transaction.TransactionId.ToString().Substring(0, 8).ToUpper()}",
            Amount = request.Transaction.Amount,
            Currency = request.Transaction.Currency
        };

        return Task.FromResult(new PaymentInitializationResponse
        {
            IsSuccess = true,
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

    public Task ProcessWebhookAsync(string payload, string signature)
    {
        _logger.LogInformation("Processing Bank webhook");
        return Task.CompletedTask;
    }
}
