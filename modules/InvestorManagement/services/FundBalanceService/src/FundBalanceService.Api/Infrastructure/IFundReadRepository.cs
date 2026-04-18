using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Infrastructure;

public interface IFundReadRepository
{
    Task<IReadOnlyList<FundSummaryDto>> GetFundSummariesAsync(CancellationToken cancellationToken);
    Task<FundDetailsDto?> GetFundByIdAsync(string fundId, bool includeDeleted, CancellationToken cancellationToken);
    Task<FundDetailsDto> CreateFundAsync(CreateFundRequestDto request, Guid actorId, CancellationToken cancellationToken);
    Task<FundDetailsDto?> UpdateFundAsync(string fundId, UpdateFundRequestDto request, Guid actorId, CancellationToken cancellationToken);
    Task<FundDetailsDto?> SoftDeleteFundAsync(string fundId, Guid actorId, CancellationToken cancellationToken);

    Task<NetFlowsOverviewDto> GetNetFlowsOverviewAsync(DateOnly asOf, CancellationToken cancellationToken);

    Task<IReadOnlyList<FundFlowEntryDto>> GetFundFlowsAsync(FundFlowsQuery query, CancellationToken cancellationToken);

    Task<InvestorWalletSummaryDto> GetInvestorWalletSummaryAsync(Guid investorId, CancellationToken cancellationToken);

    Task<InvestorWalletTransactionsResponseDto> GetInvestorWalletTransactionsAsync(
        Guid investorId,
        InvestorWalletTransactionsQuery query,
        CancellationToken cancellationToken);

    Task<InvestorCertificatePositionDto> GetInvestorCertificatePositionAsync(
        Guid investorId,
        string fundId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InvestorCertificatePositionDto>> GetInvestorCertificatePositionsAllFundsAsync(
        Guid investorId,
        CancellationToken cancellationToken);

    Task<FundCapTableResponseDto> GetFundCertificateCapTableAsync(
        FundCapTableQuery query,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CertificateLedgerReconciliationRowDto>> GetCertificateLedgerReconciliationAsync(
        string? fundId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InvestorCertificateMovementDto>> GetInvestorCertificateMovementsAsync(
        Guid investorId,
        string fundId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<InvestorCertificateMovementDto> PostInvestorCertificateMovementAsync(
        Guid investorId,
        string fundId,
        CertificateMovementType type,
        decimal units,
        decimal amount,
        string currency,
        string? referenceId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto> CreateCertificateRequestAsync(
        AdminCertificateRequestCreateDto request,
        Guid submittedBy,
        CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto> CreateInvestorCertificateRequestAsync(
        InvestorCertificateRequestSubmitDto request,
        Guid investorId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCertificateRequestDto>> GetCertificateRequestsAsync(
        AdminCertificateRequestsQuery query,
        CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto?> GetCertificateRequestByIdAsync(Guid requestId, CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto?> ApproveCertificateRequestAsync(
        Guid requestId,
        Guid reviewerId,
        string? note,
        CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto?> RejectCertificateRequestAsync(
        Guid requestId,
        Guid reviewerId,
        string note,
        CancellationToken cancellationToken);

    Task<AdminCertificateRequestDto?> ExecuteCertificateRequestAsync(
        Guid requestId,
        Guid executorId,
        string? note,
        CancellationToken cancellationToken);

    Task<InvestorCertificatePositionDto> GetInvestorCertificatePositionForAdminAsync(
        Guid investorId,
        string fundId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InvestorCertificateMovementDto>> GetInvestorCertificateMovementsForAdminAsync(
        Guid investorId,
        string fundId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

