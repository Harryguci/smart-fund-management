using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Infrastructure;

public interface IFundReadRepository
{
    Task<IReadOnlyList<FundSummaryDto>> GetFundSummariesAsync(CancellationToken cancellationToken);

    Task<NetFlowsOverviewDto> GetNetFlowsOverviewAsync(DateOnly asOf, CancellationToken cancellationToken);

    Task<IReadOnlyList<FundFlowEntryDto>> GetFundFlowsAsync(FundFlowsQuery query, CancellationToken cancellationToken);
}

