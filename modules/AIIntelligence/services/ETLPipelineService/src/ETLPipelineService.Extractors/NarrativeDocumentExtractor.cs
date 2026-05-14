using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;

namespace ETLPipelineService.Extractors;

public sealed class NarrativeDocumentExtractor : IExtractor<NarrativeDocument>
{
    private readonly INarrativeDocumentProvider _provider;

    public NarrativeDocumentExtractor(INarrativeDocumentProvider provider)
    {
        _provider = provider;
    }

    public async IAsyncEnumerable<NarrativeDocument> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var document in _provider.GetNarrativeDocumentsAsync(ct: ct))
        {
            yield return document;
        }
    }
}
