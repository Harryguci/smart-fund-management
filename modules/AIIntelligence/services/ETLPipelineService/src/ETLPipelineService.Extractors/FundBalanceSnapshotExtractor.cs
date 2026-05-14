using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;

namespace ETLPipelineService.Extractors;

public sealed class FundBalanceSnapshotExtractor : IExtractor<FundSnapshot>
{
    private readonly IFundBalanceProvider _provider;

    public FundBalanceSnapshotExtractor(IFundBalanceProvider provider)
    {
        _provider = provider;
    }

    public async IAsyncEnumerable<FundSnapshot> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var snapshot in _provider.GetFundSnapshotsAsync(ct: ct))
        {
            yield return snapshot;
        }
    }
}
