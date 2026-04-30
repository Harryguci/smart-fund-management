namespace ETLPipelineService.Core.Interfaces;

public interface IEmbeddingService
{
    Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default);
    Task<float[][]> GetBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken ct = default);
}
