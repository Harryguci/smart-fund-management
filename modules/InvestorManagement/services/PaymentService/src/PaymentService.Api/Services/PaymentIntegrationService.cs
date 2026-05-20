using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Api.Events;
using PaymentService.Api.Infrastructure;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Providers.PayOS;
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
    public string? DepositFlow { get; set; }
}

public sealed class RecordOfflineDepositDto
{
    public Guid InvestorId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? ReviewNote { get; set; }
    public string? EvidenceReference { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    public string? BankReference { get; set; }
}

public interface IPaymentIntegrationService
{
    Task<PaymentInitializationResponse> InitiateDepositAsync(PaymentRequestDto request);
    Task<PaymentTransaction?> GetTransactionStatusAsync(Guid transactionId);
    Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit);
    Task<IReadOnlyList<PaymentTransaction>> GetAdminDepositsAsync(
        PaymentStatus? status,
        string? depositFlow,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize);
    Task<PaymentTransaction> RecordOfflineDepositAsync(RecordOfflineDepositDto request, Guid specialistId);
    Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
        Guid investorId,
        PaymentStatus? status,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize);
    Task<PaymentTransaction?> ConfirmManualDepositAsync(Guid transactionId, Guid specialistId, string? reviewNote, string? evidenceReference);
    Task<PaymentTransaction?> RejectManualDepositAsync(Guid transactionId, Guid specialistId, string? reviewNote, string? evidenceReference);
    Task<bool> ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature);
    Task<PaymentTransaction?> SyncDepositAsync(Guid transactionId, Guid investorId);
    Task<bool> ReplayWalletCreditAsync(Guid transactionId, Guid investorId);
    Task<PaymentTransaction?> CompleteDepositForTestingAsync(Guid transactionId);
}

public class PaymentIntegrationService : IPaymentIntegrationService
{
    private readonly IPaymentTransactionRepository _repository;
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly RabbitMqPublisher _publisher;
    private readonly IPaymentAuditRecorder _auditRecorder;
    private readonly IInvestorProfileValidator _investorProfileValidator;
    private readonly PayOsOptions _payOsOptions;
    private readonly ILogger<PaymentIntegrationService> _logger;

    public PaymentIntegrationService(
        IPaymentTransactionRepository repository,
        IPaymentGatewayFactory gatewayFactory,
        RabbitMqPublisher publisher,
        IPaymentAuditRecorder auditRecorder,
        IInvestorProfileValidator investorProfileValidator,
        IOptions<PayOsOptions> payOsOptions,
        ILogger<PaymentIntegrationService> logger)
    {
        _repository = repository;
        _gatewayFactory = gatewayFactory;
        _publisher = publisher;
        _auditRecorder = auditRecorder;
        _investorProfileValidator = investorProfileValidator;
        _payOsOptions = payOsOptions.Value;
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

        var transactionId = Guid.NewGuid();
        var depositFlow = NormalizeDepositFlow(request.DepositFlow, request.Provider);
        var transferReference = $"SF-{transactionId.ToString("N")[..8].ToUpperInvariant()}";
        long? payOsOrderCode = request.Provider == PaymentProviderType.PayOS
            ? PayOsOrderCodeGenerator.FromTransactionId(transactionId)
            : null;

        var transaction = new PaymentTransaction
        {
            TransactionId = transactionId,
            InvestorId = request.InvestorId,
            Type = TransactionType.Deposit,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = PaymentStatus.Pending,
            Method = request.Method,
            Provider = request.Provider,
            IdempotencyKey = request.IdempotencyKey,
            InitiatedAt = DateTime.UtcNow,
            DepositFlow = depositFlow,
            TransferReference = transferReference,
            PayOsOrderCode = payOsOrderCode
        };

        await _repository.InsertAsync(transaction);

        var gateway = _gatewayFactory.GetGateway(request.Provider);
        var initRequest = new PaymentInitializationRequest
        {
            Transaction = transaction,
            DepositFlow = depositFlow,
            ReturnUrl = _payOsOptions.ReturnUrl,
            CancelUrl = _payOsOptions.CancelUrl
        };

        var initResponse = await gateway.CreatePaymentAsync(initRequest);

        if (initResponse.IsSuccess)
        {
            if (!string.IsNullOrEmpty(initResponse.ExternalReferenceId))
            {
                transaction.ExternalTransactionId = initResponse.ExternalReferenceId;
            }

            if (payOsOrderCode.HasValue)
            {
                transaction.PayOsOrderCode = payOsOrderCode;
            }

            await _repository.UpdateAsync(transaction);
        }
        else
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
        return _repository.GetPendingReviewDepositsAsync(limit);
    }

    public Task<IReadOnlyList<PaymentTransaction>> GetAdminDepositsAsync(
        PaymentStatus? status,
        string? depositFlow,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize)
    {
        return _repository.GetAdminDepositsAsync(status, depositFlow, fromUtc, toUtc, page, pageSize);
    }

    public async Task<PaymentTransaction> RecordOfflineDepositAsync(RecordOfflineDepositDto request, Guid specialistId)
    {
        if (request.Amount <= 0)
        {
            throw new InvalidOperationException("Deposit amount must be greater than zero.");
        }

        var validation = await _investorProfileValidator.ValidateForDepositAsync(request.InvestorId);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(validation.ErrorMessage ?? "Investor is not eligible for deposits.");
        }

        var investorUserId = validation.UserId ?? request.InvestorId;
        var transactionId = Guid.NewGuid();
        var transferReference = !string.IsNullOrWhiteSpace(request.BankReference)
            ? request.BankReference.Trim()
            : $"SF-{transactionId.ToString("N")[..8].ToUpperInvariant()}";

        var transaction = new PaymentTransaction
        {
            TransactionId = transactionId,
            InvestorId = investorUserId,
            Type = TransactionType.Deposit,
            Amount = request.Amount,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency,
            Status = PaymentStatus.Pending,
            Method = PaymentMethod.BankTransfer,
            Provider = PaymentProviderType.ManualBankTransfer,
            InitiatedAt = request.ReceivedAtUtc ?? DateTime.UtcNow,
            DepositFlow = "offline",
            TransferReference = transferReference,
            RequiresManualReview = true,
            ReviewNote = request.ReviewNote,
            EvidenceReference = request.EvidenceReference,
            ProviderRawStatus = "OfflineDepositRecorded"
        };

        await _repository.InsertAsync(transaction);

        _logger.LogInformation(
            "Recorded offline deposit {TransactionId} for investor {InvestorId} by specialist {SpecialistId}",
            transaction.TransactionId,
            transaction.InvestorId,
            specialistId);

        return transaction;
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

        if (!CanSpecialistReview(transaction))
        {
            throw new InvalidOperationException("This deposit is not eligible for specialist confirmation.");
        }

        transaction.Status = PaymentStatus.Completed;
        transaction.CompletedAt = DateTime.UtcNow;
        transaction.ReviewedBy = specialistId;
        transaction.ReviewedAt = DateTime.UtcNow;
        transaction.ReviewNote = reviewNote;
        transaction.EvidenceReference = evidenceReference;
        transaction.RequiresManualReview = false;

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

        if (!CanSpecialistReview(transaction))
        {
            throw new InvalidOperationException("This deposit is not eligible for specialist rejection.");
        }

        transaction.Status = PaymentStatus.Failed;
        transaction.CompletedAt = DateTime.UtcNow;
        transaction.ReviewedBy = specialistId;
        transaction.ReviewedAt = DateTime.UtcNow;
        transaction.ReviewNote = reviewNote;
        transaction.EvidenceReference = evidenceReference;
        transaction.RequiresManualReview = false;

        await _repository.UpdateAsync(transaction);
        return transaction;
    }

    public async Task<bool> ProcessWebhookAsync(PaymentProviderType provider, string payload, string signature)
    {
        var gateway = _gatewayFactory.GetGateway(provider);
        var result = await gateway.ProcessWebhookAsync(payload, signature);
        if (!result.IsValid)
        {
            _logger.LogWarning("Ignoring invalid webhook from provider {Provider}", provider);
            return false;
        }

        return await ApplyProviderResultAsync(provider, result);
    }

    public async Task<PaymentTransaction?> SyncDepositAsync(Guid transactionId, Guid investorId)
    {
        var transaction = await _repository.GetByIdAsync(transactionId);
        if (transaction is null || transaction.InvestorId != investorId)
        {
            return null;
        }

        if (transaction.Status == PaymentStatus.Completed)
        {
            return transaction;
        }

        if (transaction.Provider != PaymentProviderType.PayOS)
        {
            return transaction;
        }

        var gateway = _gatewayFactory.GetGateway(PaymentProviderType.PayOS);
        if (gateway is not PayOsGateway payOsGateway)
        {
            return transaction;
        }

        var result = await payOsGateway.TryResolveStatusFromProviderAsync(transaction);
        if (result is null || !result.IsValid)
        {
            return await _repository.GetByIdAsync(transactionId);
        }

        result.InternalTransactionId = transaction.TransactionId;
        await ApplyProviderResultAsync(PaymentProviderType.PayOS, result);
        _logger.LogInformation("PayOS deposit synced from provider for {TransactionId}", transactionId);

        return await _repository.GetByIdAsync(transactionId);
    }

    public async Task<bool> ReplayWalletCreditAsync(Guid transactionId, Guid investorId)
    {
        var transaction = await _repository.GetByIdAsync(transactionId);
        if (transaction is null || transaction.InvestorId != investorId)
        {
            return false;
        }

        if (transaction.Status != PaymentStatus.Completed)
        {
            return false;
        }

        await PublishConfirmedEventAsync(transaction);
        _logger.LogInformation("Replayed wallet credit event for transaction {TransactionId}", transactionId);
        return true;
    }

    private async Task<bool> ApplyProviderResultAsync(PaymentProviderType provider, PaymentWebhookResult result)
    {
        PaymentTransaction? transaction = null;
        if (result.InternalTransactionId.HasValue)
        {
            transaction = await _repository.GetByIdAsync(result.InternalTransactionId.Value);
        }

        if (transaction is null && result.PayOsOrderCode.HasValue)
        {
            transaction = await _repository.GetByPayOsOrderCodeAsync(result.PayOsOrderCode.Value);
        }

        if (transaction is null && !string.IsNullOrWhiteSpace(result.ExternalReferenceId))
        {
            transaction = await _repository.GetByExternalTransactionIdAsync(result.ExternalReferenceId);
        }

        if (transaction is null)
        {
            _logger.LogWarning(
                "Webhook transaction not found. Provider={Provider}, ExternalReference={ExternalReference}, OrderCode={OrderCode}",
                provider,
                result.ExternalReferenceId,
                result.PayOsOrderCode);
            return false;
        }

        if (transaction.Status == PaymentStatus.Completed && result.Status == PaymentStatus.Completed)
        {
            _logger.LogInformation("Webhook completed transaction already handled: {TransactionId}", transaction.TransactionId);
            return true;
        }

        if (transaction.Status is PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            _logger.LogInformation(
                "Ignoring webhook update for terminal transaction {TransactionId} with status {Status}",
                transaction.TransactionId,
                transaction.Status);
            return true;
        }

        transaction.WebhookReceivedAt = DateTime.UtcNow;
        transaction.ProviderRawStatus = result.ProviderCode ?? result.ProviderMessage;

        if (result.Status == PaymentStatus.Completed &&
            result.Amount.HasValue &&
            result.Amount.Value != transaction.Amount)
        {
            _logger.LogWarning(
                "Webhook amount mismatch for {TransactionId}. Expected {Expected}, got {Actual}",
                transaction.TransactionId,
                transaction.Amount,
                result.Amount.Value);

            transaction.Status = PaymentStatus.Processing;
            transaction.RequiresManualReview = true;
            transaction.ProviderRawStatus = "AmountMismatch";
            await _repository.UpdateAsync(transaction);
            return true;
        }

        if (result.Status == PaymentStatus.Completed &&
            DepositFlowRules.ShouldDeferWalletCreditOnProviderPaid(transaction))
        {
            transaction.Status = PaymentStatus.Processing;
            transaction.RequiresManualReview = true;
            transaction.ProviderRawStatus = DepositFlowRules.PaidAwaitingSpecialistReview;
            transaction.CompletedAt = null;

            if (!string.IsNullOrWhiteSpace(result.ExternalReferenceId))
            {
                transaction.ExternalTransactionId = result.ExternalReferenceId;
            }

            await _repository.UpdateAsync(transaction);
            _logger.LogInformation(
                "PayOS VietQR payment received for {TransactionId}; awaiting specialist confirmation",
                transaction.TransactionId);
            return true;
        }

        transaction.Status = result.Status == PaymentStatus.Completed
            ? PaymentStatus.Completed
            : result.Status;

        if (result.Status is PaymentStatus.Completed or PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            transaction.CompletedAt = result.OccurredAtUtc == default ? DateTime.UtcNow : result.OccurredAtUtc;
        }

        if (!string.IsNullOrWhiteSpace(result.ExternalReferenceId))
        {
            transaction.ExternalTransactionId = result.ExternalReferenceId;
        }

        await _repository.UpdateAsync(transaction);

        if (DepositFlowRules.ShouldPublishWalletCredit(transaction, transaction.Status))
        {
            await PublishConfirmedEventAsync(transaction);
        }

        return true;
    }

    public async Task<PaymentTransaction?> CompleteDepositForTestingAsync(Guid transactionId)
    {
        var transaction = await _repository.GetByIdAsync(transactionId);
        if (transaction is null || transaction.Type != TransactionType.Deposit)
        {
            return null;
        }

        if (transaction.Status == PaymentStatus.Completed)
        {
            return transaction;
        }

        transaction.Status = PaymentStatus.Completed;
        transaction.CompletedAt = DateTime.UtcNow;
        transaction.ProviderRawStatus = "test-complete";
        await _repository.UpdateAsync(transaction);
        await PublishConfirmedEventAsync(transaction);
        return transaction;
    }

    private static bool CanSpecialistReview(PaymentTransaction transaction)
    {
        if (transaction.Type != TransactionType.Deposit)
        {
            return false;
        }

        if (transaction.Status == PaymentStatus.Processing)
        {
            return transaction.RequiresManualReview;
        }

        if (transaction.Status != PaymentStatus.Pending)
        {
            return false;
        }

        return transaction.Provider == PaymentProviderType.ManualBankTransfer
            || transaction.RequiresManualReview;
    }

    private static string? NormalizeDepositFlow(string? depositFlow, PaymentProviderType provider)
    {
        if (provider != PaymentProviderType.PayOS)
        {
            return depositFlow;
        }

        if (string.Equals(depositFlow, "checkout", StringComparison.OrdinalIgnoreCase))
        {
            return "checkout";
        }

        return "vietqr";
    }

    private async Task PublishConfirmedEventAsync(PaymentTransaction transaction)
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
            Purpose = "WalletTopUp",
            DepositFlow = transaction.DepositFlow
        };
        await _publisher.PublishAsync("payments.deposit.confirmed", evt, CancellationToken.None);
        await _auditRecorder.RecordDepositConfirmedAsync(transaction, evt, CancellationToken.None);
    }
}
