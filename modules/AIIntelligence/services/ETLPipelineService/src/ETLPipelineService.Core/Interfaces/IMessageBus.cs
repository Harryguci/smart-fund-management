namespace ETLPipelineService.Core.Interfaces;

public interface IMessageBus
{
    Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default);
}
