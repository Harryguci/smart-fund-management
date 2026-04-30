using System.Net.Http.Json;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Infrastructure.Services;

public class RagEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RagEmbeddingService> _logger;

    public RagEmbeddingService(HttpClient httpClient, ILogger<RagEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/v1/embeddings", new { text }, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken: ct);
        return result?.Embedding ?? Array.Empty<float>();
    }

    public async Task<float[][]> GetBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/v1/embeddings/batch", new { texts }, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<BatchEmbeddingResponse>(cancellationToken: ct);
        return result?.Embeddings ?? Array.Empty<float[]>();
    }

    private record EmbeddingResponse(float[] Embedding);
    private record BatchEmbeddingResponse(float[][] Embeddings);
}
