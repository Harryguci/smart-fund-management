namespace ETLPipelineService.Core.Interfaces;

public interface ILoader<T>
{
    Task LoadAsync(T data, CancellationToken ct = default);
}
