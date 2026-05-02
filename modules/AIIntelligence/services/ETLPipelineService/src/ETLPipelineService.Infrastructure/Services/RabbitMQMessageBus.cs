using System.Text;
using System.Text.Json;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ETLPipelineService.Infrastructure.Services;

public class RabbitMQMessageBus : IMessageBus, IAsyncDisposable
{
    private readonly ILogger<RabbitMQMessageBus> _logger;
    private readonly string _exchangeName;
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly ConnectionFactory _factory;

    public RabbitMQMessageBus(IConfiguration configuration, ILogger<RabbitMQMessageBus> logger)
    {
        _logger = logger;
        _exchangeName = configuration["RabbitMQ:Exchange"] ?? "SFMS.AIIntelligence";
        
        var connectionString = configuration.GetConnectionString("RabbitMQConnection") 
                             ?? "amqp://sfms:changeme_rabbit@localhost:5672/sfms";
        
        _factory = new ConnectionFactory { Uri = new Uri(connectionString) };
    }

    public async Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default)
    {
        try
        {
            if (_connection == null || !_connection.IsOpen)
            {
                _connection = await _factory.CreateConnectionAsync(ct);
                _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
                
                await _channel.ExchangeDeclareAsync(
                    exchange: _exchangeName, 
                    type: ExchangeType.Topic, 
                    durable: true,
                    cancellationToken: ct);
            }

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            await _channel!.BasicPublishAsync(
                exchange: _exchangeName,
                routingKey: routingKey,
                body: body,
                cancellationToken: ct);

            _logger.LogDebug("Published message to {Exchange} with routing key {RoutingKey}", _exchangeName, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message to RabbitMQ");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null) await _channel.CloseAsync();
        if (_connection != null) await _connection.CloseAsync();
    }
}
