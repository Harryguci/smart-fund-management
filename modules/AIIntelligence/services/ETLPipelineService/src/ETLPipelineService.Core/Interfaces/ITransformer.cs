namespace ETLPipelineService.Core.Interfaces;

public interface ITransformer<TIn, TOut>
{
    Task<TOut> TransformAsync(TIn input, CancellationToken ct = default);
}
