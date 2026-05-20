using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PaymentService.Api.Infrastructure;
using PaymentService.Api.Interfaces;
using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Providers.PayOS;
using PaymentService.Api.Repositories;
using PaymentService.Api.Services;
using SmartFund.Audit.Ingest;

namespace PaymentService.Tests;

public class RecordOfflineDepositTests
{
    [Fact]
    public async Task RecordOfflineDepositAsync_CreatesPendingManualTransferEligibleForReview()
    {
        var repository = new InMemoryPaymentTransactionRepository();
        var service = CreateService(repository, new AlwaysValidInvestorProfileValidator());

        var specialistId = Guid.NewGuid();
        var investorUserId = Guid.NewGuid();

        var transaction = await service.RecordOfflineDepositAsync(
            new RecordOfflineDepositDto
            {
                InvestorId = investorUserId,
                Amount = 250_000,
                Currency = "VND",
                ReviewNote = "Bank receipt verified",
                EvidenceReference = "FT-123"
            },
            specialistId);

        Assert.Equal(PaymentStatus.Pending, transaction.Status);
        Assert.Equal(PaymentProviderType.ManualBankTransfer, transaction.Provider);
        Assert.Equal("offline", transaction.DepositFlow);
        Assert.True(transaction.RequiresManualReview);

        var confirmed = await service.ConfirmManualDepositAsync(
            transaction.TransactionId,
            specialistId,
            "Approved",
            "FT-123");

        Assert.NotNull(confirmed);
        Assert.Equal(PaymentStatus.Completed, confirmed!.Status);
    }

    [Fact]
    public async Task RecordOfflineDepositAsync_RejectsInvalidInvestor()
    {
        var repository = new InMemoryPaymentTransactionRepository();
        var service = CreateService(repository, new RejectingInvestorProfileValidator("Investor profile was not found."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RecordOfflineDepositAsync(
                new RecordOfflineDepositDto
                {
                    InvestorId = Guid.NewGuid(),
                    Amount = 100_000
                },
                Guid.NewGuid()));
    }

    private static PaymentIntegrationService CreateService(
        IPaymentTransactionRepository repository,
        IInvestorProfileValidator investorProfileValidator)
    {
        var gateways = new List<IPaymentGateway>
        {
            new PayOsGateway(NullLogger<PayOsGateway>.Instance, Options.Create(new PayOsOptions()))
        };

        var configuration = new ConfigurationBuilder().Build();
        var publisher = new RabbitMqPublisher(configuration, NullLogger<RabbitMqPublisher>.Instance);

        return new PaymentIntegrationService(
            repository,
            new FakePaymentGatewayFactory(gateways),
            publisher,
            new PaymentAuditRecorder(new NullAuditIngestClient()),
            investorProfileValidator,
            Options.Create(new PayOsOptions()),
            NullLogger<PaymentIntegrationService>.Instance);
    }

    private sealed class AlwaysValidInvestorProfileValidator : IInvestorProfileValidator
    {
        public Task<InvestorProfileValidationResult> ValidateForDepositAsync(
            Guid investorUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new InvestorProfileValidationResult
            {
                IsValid = true,
                UserId = investorUserId
            });
    }

    private sealed class RejectingInvestorProfileValidator(string message) : IInvestorProfileValidator
    {
        public Task<InvestorProfileValidationResult> ValidateForDepositAsync(
            Guid investorUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new InvestorProfileValidationResult
            {
                IsValid = false,
                ErrorMessage = message
            });
    }

    private sealed class FakePaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways) : IPaymentGatewayFactory
    {
        public IPaymentGateway GetGateway(PaymentProviderType provider) =>
            gateways.First(g => g.ProviderType == provider);
    }

    private sealed class InMemoryPaymentTransactionRepository : IPaymentTransactionRepository
    {
        private readonly Dictionary<Guid, PaymentTransaction> _store = new();

        public Task<PaymentTransaction?> GetByIdAsync(Guid transactionId) =>
            Task.FromResult(_store.TryGetValue(transactionId, out var tx) ? Clone(tx) : null);

        public Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey) =>
            Task.FromResult(_store.Values.FirstOrDefault(x => x.IdempotencyKey == idempotencyKey));

        public Task<PaymentTransaction?> GetByExternalTransactionIdAsync(string externalTransactionId) =>
            Task.FromResult(_store.Values.FirstOrDefault(x => x.ExternalTransactionId == externalTransactionId));

        public Task<PaymentTransaction?> GetByPayOsOrderCodeAsync(long payOsOrderCode) =>
            Task.FromResult(_store.Values.FirstOrDefault(x => x.PayOsOrderCode == payOsOrderCode));

        public Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit) =>
            GetPendingReviewDepositsAsync(limit);

        public Task<IReadOnlyList<PaymentTransaction>> GetPendingReviewDepositsAsync(int limit) =>
            Task.FromResult<IReadOnlyList<PaymentTransaction>>(_store.Values
                .Where(x => x.Type == TransactionType.Deposit && x.Status == PaymentStatus.Pending)
                .Take(limit)
                .Select(Clone)
                .ToList());

        public Task<IReadOnlyList<PaymentTransaction>> GetAdminDepositsAsync(
            PaymentStatus? status,
            string? depositFlow,
            DateTime? fromUtc,
            DateTime? toUtc,
            int page,
            int pageSize) =>
            Task.FromResult<IReadOnlyList<PaymentTransaction>>(_store.Values.Select(Clone).ToList());

        public Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
            Guid investorId,
            PaymentStatus? status,
            DateTime? fromUtc,
            DateTime? toUtc,
            int page,
            int pageSize) =>
            Task.FromResult<IReadOnlyList<PaymentTransaction>>(_store.Values
                .Where(x => x.InvestorId == investorId)
                .Select(Clone)
                .ToList());

        public Task InsertAsync(PaymentTransaction transaction)
        {
            _store[transaction.TransactionId] = Clone(transaction);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(PaymentTransaction transaction)
        {
            _store[transaction.TransactionId] = Clone(transaction);
            return Task.CompletedTask;
        }

        private static PaymentTransaction Clone(PaymentTransaction source) => new()
        {
            TransactionId = source.TransactionId,
            InvestorId = source.InvestorId,
            Type = source.Type,
            Amount = source.Amount,
            Currency = source.Currency,
            Status = source.Status,
            Method = source.Method,
            Provider = source.Provider,
            IdempotencyKey = source.IdempotencyKey,
            InitiatedAt = source.InitiatedAt,
            CompletedAt = source.CompletedAt,
            DepositFlow = source.DepositFlow,
            RequiresManualReview = source.RequiresManualReview,
            TransferReference = source.TransferReference,
            ReviewedBy = source.ReviewedBy,
            ReviewedAt = source.ReviewedAt,
            ReviewNote = source.ReviewNote,
            EvidenceReference = source.EvidenceReference,
            ProviderRawStatus = source.ProviderRawStatus,
            PayOsOrderCode = source.PayOsOrderCode,
            ExternalTransactionId = source.ExternalTransactionId
        };
    }
}
