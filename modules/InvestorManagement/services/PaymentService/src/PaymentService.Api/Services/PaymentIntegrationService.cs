using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Repositories;

namespace PaymentService.Api.Services;

public class PaymentRequestDto
{
    public Guid InvestorId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public PaymentMethod Method { get; set; }
    public PaymentProviderType Provider { get; set; }
    public string? IdempotencyKey { get; set; }
}

public interface IPaymentIntegrationService
{
    Task<PaymentInitializationResponse> InitiateDepositAsync(PaymentRequestDto request);
    Task<PaymentTransaction?> GetTransactionStatusAsync(Guid transactionId);
    Task ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature);
}

public class PaymentIntegrationService : IPaymentIntegrationService
{
    private readonly IPaymentTransactionRepository _repository;
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly ILogger<PaymentIntegrationService> _logger;

    public PaymentIntegrationService(
        IPaymentTransactionRepository repository,
        IPaymentGatewayFactory gatewayFactory,
        ILogger<PaymentIntegrationService> logger)
    {
        _repository = repository;
        _gatewayFactory = gatewayFactory;
        _logger = logger;
    }

    public async Task<PaymentInitializationResponse> InitiateDepositAsync(PaymentRequestDto request)
    {
        _logger.LogInformation("Initiating deposit for Investor {InvestorId}", request.InvestorId);

        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var existingTx = await _repository.GetByIdempotencyKeyAsync(request.IdempotencyKey);
            if (existingTx != null)
            {
                _logger.LogInformation("Returning existing transaction for IdempotencyKey {Key}", request.IdempotencyKey);
                // Return generic response or retrieve original response based on existingTx. ExternalTransactionId
                return new PaymentInitializationResponse { IsSuccess = true, ExternalReferenceId = existingTx.ExternalTransactionId };
            }
        }

        var transaction = new PaymentTransaction
        {
            TransactionId = Guid.NewGuid(),
            InvestorId = request.InvestorId,
            Type = TransactionType.Deposit,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = PaymentStatus.Pending,
            Method = request.Method,
            Provider = request.Provider,
            IdempotencyKey = request.IdempotencyKey,
            InitiatedAt = DateTime.UtcNow
        };

        // 1. Save pending transaction to DB
        await _repository.InsertAsync(transaction);

        // 2. Get the corresponding gateway
        var gateway = _gatewayFactory.GetGateway(request.Provider);

        // 3. Initiate payment with the gateway
        var initRequest = new PaymentInitializationRequest
        {
            Transaction = transaction
            // ReturnUrl, CancelUrl can be populated here from config
        };

        var initResponse = await gateway.CreatePaymentAsync(initRequest);

        if (initResponse.IsSuccess && !string.IsNullOrEmpty(initResponse.ExternalReferenceId))
        {
            // 4. Update transaction with external reference ID if returned
            transaction.ExternalTransactionId = initResponse.ExternalReferenceId;
            // The status might still be pending or processing depending on provider
            await _repository.UpdateAsync(transaction);
        }
        else if (!initResponse.IsSuccess)
        {
            _logger.LogWarning("Payment initialization failed for Transaction {TransactionId}", transaction.TransactionId);
            transaction.Status = PaymentStatus.Failed;
            await _repository.UpdateAsync(transaction);
        }

        return initResponse;
    }

    public async Task<PaymentTransaction?> GetTransactionStatusAsync(Guid transactionId)
    {
        return await _repository.GetByIdAsync(transactionId);
    }

    public async Task ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature)
    {
        var gateway = _gatewayFactory.GetGateway(provider);
        await gateway.ProcessWebhookAsync(payload, signature);
        
        // The gateway should parse the payload, extract external transaction ID,
        // map it to our internal TransactionId, and then we update the database status.
        // For brevity in this mock, we assume the gateway fires an event or directly updates the repo.
    }
}
