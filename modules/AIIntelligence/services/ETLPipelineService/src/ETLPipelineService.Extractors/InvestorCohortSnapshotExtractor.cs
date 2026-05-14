using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;

namespace ETLPipelineService.Extractors;

public sealed class InvestorCohortSnapshotExtractor : IExtractor<InvestorCohortSnapshot>
{
    private readonly IInvestorCohortProvider _provider;

    public InvestorCohortSnapshotExtractor(IInvestorCohortProvider provider)
    {
        _provider = provider;
    }

    public async IAsyncEnumerable<InvestorCohortSnapshot> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var snapshot in _provider.GetInvestorCohortSnapshotsAsync(ct: ct))
        {
            yield return snapshot;
        }
    }
}
