using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Api.Events;
using PaymentService.Api.Infrastructure;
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
    Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit);
    Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
        Guid investorId,
        PaymentStatus? status,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize);
    Task<PaymentTransaction?> ConfirmManualDepositAsync(Guid transactionId, Guid specialistId, string? reviewNote, string? evidenceReference);
    Task<PaymentTransaction?> RejectManualDepositAsync(Guid transactionId, Guid specialistId, string? reviewNote, string? evidenceReference);
    Task ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature);
}

public class PaymentIntegrationService : IPaymentIntegrationService
{
    private readonly IPaymentTransactionRepository _repository;
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly RabbitMqPublisher _publisher;
    private readonly ILogger<PaymentIntegrationService> _logger;

    public PaymentIntegrationService(
        IPaymentTransactionRepository repository,
        IPaymentGatewayFactory gatewayFactory,
        RabbitMqPublisher publisher,
        ILogger<PaymentIntegrationService> logger)
    {
        _repository = repository;
        _gatewayFactory = gatewayFactory;
        _publisher = publisher;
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
                return new PaymentInitializationResponse
                {
                    IsSuccess = true,
                    TransactionId = existingTx.TransactionId,
                    ExternalReferenceId = existingTx.ExternalTransactionId
                };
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

        if (initResponse.IsSuccess && initResponse.TransactionId == Guid.Empty)
        {
            initResponse.TransactionId = transaction.TransactionId;
        }

        return initResponse;
    }

    public async Task<PaymentTransaction?> GetTransactionStatusAsync(Guid transactionId)
    {
        return await _repository.GetByIdAsync(transactionId);
    }

    public Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit)
    {
        return _repository.GetPendingManualDepositsAsync(limit);
    }

    public Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
        Guid investorId,
        PaymentStatus? status,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize)
    {
        return _repository.GetInvestorDepositsAsync(investorId, status, fromUtc, toUtc, page, pageSize);
    }

    public async Task<PaymentTransaction?> ConfirmManualDepositAsync(
        Guid transactionId,
        Guid specialistId,
        string? reviewNote,
        string? evidenceReference)
    {
        var transaction = await _repository.GetByIdAsync(transactionId);
        if (transaction is null)
        {
            return null;
        }

        if (transaction.Status == PaymentStatus.Completed)
        {
            return transaction;
        }

        if (transaction.Status is PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            throw new InvalidOperationException("Cannot confirm a failed or cancelled transaction.");
        }

        if (transaction.Type != TransactionType.Deposit || transaction.Provider != PaymentProviderType.ManualBankTransfer)
        {
            throw new InvalidOperationException("Only manual deposit transactions can be confirmed by specialist.");
        }

        transaction.Status = PaymentStatus.Completed;
        transaction.CompletedAt = DateTime.UtcNow;
        transaction.ReviewedBy = specialistId;
        transaction.ReviewedAt = DateTime.UtcNow;
        transaction.ReviewNote = reviewNote;
        transaction.EvidenceReference = evidenceReference;

        await _repository.UpdateAsync(transaction);

        await PublishConfirmedEventAsync(transaction);

        return transaction;
    }

    public async Task<PaymentTransaction?> RejectManualDepositAsync(
        Guid transactionId,
        Guid specialistId,
        string? reviewNote,
        string? evidenceReference)
    {
        var transaction = await _repository.GetByIdAsync(transactionId);
        if (transaction is null)
        {
            return null;
        }

        if (transaction.Status == PaymentStatus.Failed)
        {
            return transaction;
        }

        if (transaction.Status == PaymentStatus.Completed)
        {
            throw new InvalidOperationException("Cannot reject an already completed transaction.");
        }

        if (transaction.Type != TransactionType.Deposit || transaction.Provider != PaymentProviderType.ManualBankTransfer)
        {
            throw new InvalidOperationException("Only manual deposit transactions can be rejected by specialist.");
        }

        transaction.Status = PaymentStatus.Failed;
        transaction.CompletedAt = DateTime.UtcNow;
        transaction.ReviewedBy = specialistId;
        transaction.ReviewedAt = DateTime.UtcNow;
        transaction.ReviewNote = reviewNote;
        transaction.EvidenceReference = evidenceReference;

        await _repository.UpdateAsync(transaction);
        return transaction;
    }

    public async Task ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature)
    {
        var gateway = _gatewayFactory.GetGateway(provider);
        var result = await gateway.ProcessWebhookAsync(payload, signature);
        if (!result.IsValid)
        {
            _logger.LogWarning("Ignoring invalid webhook from provider {Provider}", provider);
            return;
        }

        PaymentTransaction? transaction = null;
        if (result.InternalTransactionId.HasValue)
        {
            transaction = await _repository.GetByIdAsync(result.InternalTransactionId.Value);
        }

        if (transaction is null && !string.IsNullOrWhiteSpace(result.ExternalReferenceId))
        {
            transaction = await _repository.GetByExternalTransactionIdAsync(result.ExternalReferenceId);
        }

        if (transaction is null)
        {
            _logger.LogWarning(
                "Webhook transaction not found. Provider={Provider}, ExternalReference={ExternalReference}, InternalId={InternalId}",
                provider,
                result.ExternalReferenceId,
                result.InternalTransactionId);
            return;
        }

        if (transaction.Status == PaymentStatus.Completed && result.Status == PaymentStatus.Completed)
        {
            _logger.LogInformation("Webhook completed transaction already handled: {TransactionId}", transaction.TransactionId);
            return;
        }

        if (transaction.Status is PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            _logger.LogInformation(
                "Ignoring webhook update for terminal transaction {TransactionId} with status {Status}",
                transaction.TransactionId,
                transaction.Status);
            return;
        }

        transaction.Status = result.Status;
        if (result.Status is PaymentStatus.Completed or PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            transaction.CompletedAt = result.OccurredAtUtc == default ? DateTime.UtcNow : result.OccurredAtUtc;
        }

        if (!string.IsNullOrWhiteSpace(result.ExternalReferenceId))
        {
            transaction.ExternalTransactionId = result.ExternalReferenceId;
        }

        await _repository.UpdateAsync(transaction);

        if (result.Status == PaymentStatus.Completed)
        {
            await PublishConfirmedEventAsync(transaction);
        }
    }

    private Task PublishConfirmedEventAsync(PaymentTransaction transaction)
    {
        var completedAt = transaction.CompletedAt ?? DateTime.UtcNow;
        var evt = new PaymentConfirmedEvent
        {
            TransactionId = transaction.TransactionId,
            InvestorId = transaction.InvestorId,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Provider = transaction.Provider,
            Method = transaction.Method,
            OccurredAtUtc = completedAt,
            Purpose = "WalletTopUp"
        };
        return _publisher.PublishAsync("payments.deposit.confirmed", evt, CancellationToken.None).AsTask();
    }
}
