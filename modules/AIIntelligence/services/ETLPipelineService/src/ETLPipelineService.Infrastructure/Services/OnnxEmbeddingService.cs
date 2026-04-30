using Microsoft.ML.Tokenizers;
using ETLPipelineService.Core.Interfaces;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Infrastructure.Services;

public class OnnxEmbeddingService : IEmbeddingService, IDisposable
{
    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;
    private readonly ILogger<OnnxEmbeddingService> _logger;

    public OnnxEmbeddingService(string modelPath, string vocabularyPath, ILogger<OnnxEmbeddingService> logger)
    {
        _logger = logger;
        _logger.LogInformation("Loading ONNX model from {Path}", modelPath);
        
        _session = new InferenceSession(modelPath);
        
        // Load vocabulary for BERT tokenizer
        using var vocabStream = File.OpenRead(vocabularyPath);
        _tokenizer = BertTokenizer.Create(vocabStream);
    }

    public Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default)
    {
        // Use EncodeToIds for simplicity if Encode is having issues
        var ids = _tokenizer.EncodeToIds(text);
        
        long[] inputIds = ids.Select(i => (long)i).ToArray();
        long[] attentionMask = Enumerable.Repeat(1L, inputIds.Length).ToArray();
        long[] tokenTypeIds = Enumerable.Repeat(0L, inputIds.Length).ToArray();

        int[] dimensions = { 1, inputIds.Length };
        
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", new DenseTensor<long>(inputIds, dimensions)),
            NamedOnnxValue.CreateFromTensor("attention_mask", new DenseTensor<long>(attentionMask, dimensions)),
            NamedOnnxValue.CreateFromTensor("token_type_ids", new DenseTensor<long>(tokenTypeIds, dimensions))
        };

        using var results = _session.Run(inputs);
        
        // BGE usually uses the [CLS] token (index 0) from the last_hidden_state
        var output = results.First().AsEnumerable<float>().ToArray();
        
        // If the output is the full sequence, we take the first 1024 values (CLS token for bge-large)
        var clsEmbedding = output.Take(1024).ToArray();

        return Task.FromResult(clsEmbedding);
    }

    public async Task<float[][]> GetBatchEmbeddingsAsync(IEnumerable<string> texts, CancellationToken ct = default)
    {
        var results = new List<float[]>();
        foreach (var text in texts)
        {
            results.Add(await GetEmbeddingAsync(text, ct));
        }
        return results.ToArray();
    }

    public void Dispose()
    {
        _session.Dispose();
    }
}
