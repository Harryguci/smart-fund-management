using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Infrastructure;

internal interface ITradingPortfolioMoneyFlowClient
{
    Task RecordCertificateSettlementAsync(
        string fundId,
        string settlementKey,
        CertificateMovementType movementType,
        decimal amount,
        string currency,
        Guid investorId,
        string? referenceId,
        string actor,
        CancellationToken cancellationToken);
}
