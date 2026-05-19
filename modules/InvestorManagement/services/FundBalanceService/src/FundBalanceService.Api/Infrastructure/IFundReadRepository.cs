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

    Task<IReadOnlyList<InvestorWalletTransactionDto>> GetInvestorWalletTransactionsExportAsync(
        Guid investorId,
        InvestorWalletTransactionsQuery query,
        CancellationToken cancellationToken);

    Task<InvestorWalletAdjustmentResponseDto> AdjustInvestorWalletAsync(
        Guid investorId,
        InvestorWalletAdjustmentRequestDto request,
        Guid adjustedBy,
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
        string? fundId,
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

    // Investor Voting Methods
    Task<VotingProposalDto> CreateVotingProposalAsync(
        VotingProposalCreateDto request,
        Guid createdBy,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VotingProposalDto>> GetVotingProposalsAsync(
        VotingProposalsQuery query,
        CancellationToken cancellationToken);

    Task<VotingProposalDto?> GetVotingProposalByIdAsync(
        Guid proposalId,
        CancellationToken cancellationToken);

    Task<VotingProposalDto?> PublishVotingProposalAsync(
        Guid proposalId,
        Guid publisherId,
        CancellationToken cancellationToken);

    Task<VotingProposalDto?> CloseVotingProposalAsync(
        Guid proposalId,
        Guid closerId,
        CancellationToken cancellationToken);

    Task<VotingProposalResultDto?> GetVotingProposalResultsAsync(
        Guid proposalId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VoteDto>> GetVotingProposalVotesAsync(
        Guid proposalId,
        VotesQuery query,
        CancellationToken cancellationToken);

    Task<InvestorMeetingDto> CreateInvestorMeetingAsync(
        InvestorMeetingCreateDto request,
        Guid organizerId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InvestorMeetingDto>> GetInvestorMeetingsAsync(
        InvestorMeetingsQuery query,
        CancellationToken cancellationToken);

    Task<MeetingAttendanceDto?> UpdateMeetingAttendanceAsync(
        Guid meetingId,
        MeetingAttendanceUpdateDto request,
        Guid updatedBy,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InvestorVotingProposalDto>> GetInvestorVotingProposalsAsync(
        Guid investorId,
        InvestorVotingProposalsQuery query,
        CancellationToken cancellationToken);

    Task<InvestorVoteDto> CastVoteAsync(
        Guid proposalId,
        Guid investorId,
        CastVoteDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<InvestorVoteDto?> GetInvestorVoteAsync(
        Guid proposalId,
        Guid investorId,
        CancellationToken cancellationToken);

    // NAV History
    Task<IReadOnlyList<NavHistoryEntryDto>> GetNavHistoryAsync(
        string fundId,
        NavHistoryQueryDto query,
        CancellationToken cancellationToken);

    /// <summary>
    /// Builds enriched report data for the HTML NAV dashboard report (investor-facing).
    /// </summary>
    Task<NavReportDataDto> GetNavReportDataAsync(
        string fundId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken);

    // NAV Report Management
    Task<NavReportDetailDto> CreateNavReportAsync(
        CreateNavReportRequestDto request,
        Guid createdBy,
        CancellationToken cancellationToken);

    Task<NavReportDetailDto?> PublishNavReportAsync(
        Guid reportId,
        Guid publishedBy,
        CancellationToken cancellationToken);

    Task<NavReportsListResponseDto> GetNavReportsListAsync(
        string? fundId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<NavReportDetailDto?> GetNavReportByIdAsync(
        Guid reportId,
        CancellationToken cancellationToken);

    Task<NavReportArtifactContentDto?> GetNavReportArtifactAsync(
        Guid reportId,
        string format,
        CancellationToken cancellationToken);

    Task<NavReportDetailDto?> GetLatestPublishedNavReportAsync(
        string fundId,
        CancellationToken cancellationToken);

    Task<ManagedReportDetailDto> CreateManagedReportAsync(
        CreateManagedReportRequestDto request,
        Guid createdBy,
        CancellationToken cancellationToken);

    Task<ManagedReportDetailDto?> PublishManagedReportAsync(
        Guid reportId,
        Guid publishedBy,
        CancellationToken cancellationToken);

    Task<ManagedReportsListResponseDto> GetManagedReportsListAsync(
        string? reportType,
        string? status,
        int page,
        int pageSize,
        bool publishedOnly,
        CancellationToken cancellationToken);

    Task<ManagedReportDetailDto?> GetManagedReportByIdAsync(
        Guid reportId,
        bool publishedOnly,
        CancellationToken cancellationToken);

    Task<ManagedReportAttachmentContentDto?> GetManagedReportAttachmentAsync(
        Guid reportId,
        Guid attachmentId,
        bool publishedOnly,
        CancellationToken cancellationToken);

    // Fund Flow Analytics
    Task<FundFlowAnalyticsDto> GetFundFlowAnalyticsAsync(
        string fundId,
        CancellationToken cancellationToken);

    // Admin Dashboard
    Task<IReadOnlyList<DashboardChartDataPointDto>> GetAdminDashboardChartAsync(
        int months,
        CancellationToken cancellationToken);
}

