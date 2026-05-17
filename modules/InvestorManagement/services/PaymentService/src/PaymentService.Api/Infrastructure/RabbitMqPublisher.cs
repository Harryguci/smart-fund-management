using System;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace PaymentService.Api.Infrastructure;

public sealed class RabbitMqPublisher : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = PaymentEventJsonSerializerOptions.Options;

    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly string _exchange;
    private readonly ConnectionFactory? _factory;

    private IConnection? _connection;
    private IModel? _channel;
    private readonly object _sync = new();

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;

        var rabbitSection = configuration.GetSection("RabbitMQ");
        _exchange = rabbitSection["Exchange"] ?? "SFMS.Payments";

        // Prefer ABP-style RabbitMQ:Connections:Default:* (docker-compose) over flat RabbitMQ:* from appsettings.
        // appsettings often use Host=localhost for dev machines; in Docker that must not win when Connections
        // points at the real broker (e.g. sfms-rabbitmq).
        static string? Conn(IConfiguration cfg, string key) => cfg[$"RabbitMQ:Connections:Default:{key}"];

        var host = Conn(configuration, "HostName");
        if (string.IsNullOrWhiteSpace(host))
        {
            host = rabbitSection["Host"];
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogDebug("RabbitMQ host not configured; payment events will not be published.");
            return;
        }

        var port =
            configuration.GetValue<int?>("RabbitMQ:Connections:Default:Port")
            ?? rabbitSection.GetValue<int?>("Port")
            ?? 5672;
        var virtualHost =
            Conn(configuration, "VirtualHost")
            ?? rabbitSection["VirtualHost"]
            ?? "/";
        var userName =
            Conn(configuration, "UserName")
            ?? rabbitSection["Username"]
            ?? "guest";
        var password =
            Conn(configuration, "Password")
            ?? rabbitSection["Password"]
            ?? "guest";

        _factory = new ConnectionFactory
        {
            HostName = host,
            Port = port,
            VirtualHost = virtualHost,
            UserName = userName,
            Password = password,
            DispatchConsumersAsync = true
        };
    }

    public ValueTask PublishAsync(string routingKey, object payload, CancellationToken ct)
    {
        if (_factory is null) return ValueTask.CompletedTask;

        try
        {
            EnsureConnected();
            if (_channel is null) return ValueTask.CompletedTask;

            var json = JsonSerializer.Serialize(payload, JsonOptions);
            var body = Encoding.UTF8.GetBytes(json);
            var props = _channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2;

            _channel.BasicPublish(exchange: _exchange, routingKey: routingKey, basicProperties: props, body: body);
            return ValueTask.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish RabbitMQ message (routingKey={RoutingKey})", routingKey);
            return ValueTask.CompletedTask;
        }
    }

    private void EnsureConnected()
    {
        lock (_sync)
        {
            if (_connection is { IsOpen: true } && _channel is { IsOpen: true }) return;

            _connection?.Dispose();
            _channel?.Dispose();

            _connection = _factory!.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(exchange: _exchange, type: ExchangeType.Topic, durable: true, autoDelete: false);
        }
    }

    public ValueTask DisposeAsync()
    {
        lock (_sync)
        {
            try
            {
                _channel?.Dispose();
                _connection?.Dispose();
            }
            catch
            {
                // best-effort shutdown
            }

            _channel = null;
            _connection = null;
        }

        return ValueTask.CompletedTask;
    }
}
