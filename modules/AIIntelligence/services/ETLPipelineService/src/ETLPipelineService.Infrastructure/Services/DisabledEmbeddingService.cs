using ETLPipelineService.Core.Interfaces;

namespace ETLPipelineService.Infrastructure.Services;

/// <summary>
/// Placeholder when ONNX/RAG embeddings are disabled (e.g. low-memory VPS).
/// Market/news pipelines should not be scheduled in that mode.
/// </summary>
public sealed class DisabledEmbeddingService : IEmbeddingService
{
    private const int Dimension = 1024;

    public Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default) =>
        Task.FromResult(new float[Dimension]);

    public Task<float[][]> GetBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken ct = default) =>
        Task.FromResult(texts.Select(_ => new float[Dimension]).ToArray());
}
