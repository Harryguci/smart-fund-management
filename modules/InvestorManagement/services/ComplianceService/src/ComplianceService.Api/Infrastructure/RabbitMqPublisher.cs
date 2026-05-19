using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using SmartFund.Notification.Contracts;

namespace ComplianceService.Api.Infrastructure;

internal sealed class RabbitMqPublisher : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
        _exchange = rabbitSection["Exchange"] ?? NotificationExchanges.InvestorManagement;

        var host = rabbitSection["Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogDebug("RabbitMQ host not configured; compliance notification events will not be published.");
            return;
        }

        _factory = new ConnectionFactory
        {
            HostName = host,
            Port = rabbitSection.GetValue<int?>("Port") ?? 5672,
            VirtualHost = rabbitSection["VirtualHost"] ?? "/",
            UserName = rabbitSection["Username"] ?? "guest",
            Password = rabbitSection["Password"] ?? "guest",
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

            _channel.BasicPublish(_exchange, routingKey, props, body);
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
            _channel.ExchangeDeclare(_exchange, ExchangeType.Direct, durable: true, autoDelete: false);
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
                // best-effort
            }

            _channel = null;
            _connection = null;
        }

        return ValueTask.CompletedTask;
    }
}
