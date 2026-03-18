using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace TradingService.Api.Infrastructure;

internal sealed class RabbitMqPublisher : IDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly IConnection _connection;
    private readonly IModel _channel;

    public RabbitMqPublisher(IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;

        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            UserName = _options.Username,
            Password = _options.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(exchange: _options.Exchange, type: ExchangeType.Topic, durable: true, autoDelete: false);
    }

    public Task PublishAsync<T>(string routingKey, T message, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var payload = JsonSerializer.SerializeToUtf8Bytes(message, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var props = _channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";
        props.ContentEncoding = Encoding.UTF8.WebName;

        _channel.BasicPublish(exchange: _options.Exchange, routingKey: routingKey, basicProperties: props, body: payload);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        try { _channel.Close(); } catch { /* ignore */ }
        try { _connection.Close(); } catch { /* ignore */ }
        _channel.Dispose();
        _connection.Dispose();
    }
}

internal sealed class RabbitMqOptions
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string VirtualHost { get; init; } = "/";
    public string Username { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string Exchange { get; init; } = "SFMS.Trading";
}

