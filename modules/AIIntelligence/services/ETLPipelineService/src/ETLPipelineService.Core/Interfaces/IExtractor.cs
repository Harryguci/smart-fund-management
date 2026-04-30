namespace ETLPipelineService.Core.Interfaces;

public interface IExtractor<T>
{
    IAsyncEnumerable<T> ExtractAsync(CancellationToken ct = default);
}
