using System;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace AccountingService.Application.Integration;

public interface INavCalculationNotificationPublisher
{
    Task PublishNavCalculatedAsync(
        string fundCode,
        decimal navPerShare,
        DateTime calculationDate,
        string currency,
        bool usedStaleQuotes,
        CancellationToken cancellationToken = default);
}

public sealed class RabbitMqNotificationPublisher : INavCalculationNotificationPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<RabbitMqNotificationPublisher> _logger;
    private readonly string _exchange;
    private readonly ConnectionFactory? _factory;
    private IConnection? _connection;
    private IModel? _channel;
    private readonly object _sync = new();

    public RabbitMqNotificationPublisher(IConfiguration configuration, ILogger<RabbitMqNotificationPublisher> logger)
    {
        _logger = logger;
        var rabbitSection = configuration.GetSection("RabbitMQ");
        _exchange = rabbitSection["Exchange"] ?? NotificationExchanges.FundBalance;

        var host = configuration["RabbitMQ:Connections:Default:HostName"] ?? rabbitSection["Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogDebug("RabbitMQ host not configured; NAV notification events will not be published.");
            return;
        }

        _factory = new ConnectionFactory
        {
            HostName = host,
            Port = configuration.GetValue<int?>("RabbitMQ:Connections:Default:Port")
                ?? rabbitSection.GetValue<int?>("Port")
                ?? 5672,
            VirtualHost = configuration["RabbitMQ:Connections:Default:VirtualHost"]
                ?? rabbitSection["VirtualHost"]
                ?? "/",
            UserName = configuration["RabbitMQ:Connections:Default:UserName"]
                ?? rabbitSection["Username"]
                ?? "guest",
            Password = configuration["RabbitMQ:Connections:Default:Password"]
                ?? rabbitSection["Password"]
                ?? "guest",
            DispatchConsumersAsync = true
        };
    }

    public Task PublishNavCalculatedAsync(
        string fundCode,
        decimal navPerShare,
        DateTime calculationDate,
        string currency,
        bool usedStaleQuotes,
        CancellationToken cancellationToken = default)
    {
        var payload = new NavCalculatedEvent
        {
            FundId = fundCode,
            NavValue = navPerShare,
            CalculationDate = calculationDate.Date,
            Currency = currency,
            Status = "Completed",
            AsOf = DateTimeOffset.UtcNow,
            UsedStaleQuotes = usedStaleQuotes
        };

        return PublishAsync(NotificationRoutingKeys.NavCalculated(fundCode), payload);
    }

    private Task PublishAsync(string routingKey, object payload)
    {
        if (_factory is null) return Task.CompletedTask;

        try
        {
            EnsureConnected();
            if (_channel is null) return Task.CompletedTask;

            var json = JsonSerializer.Serialize(payload, JsonOptions);
            var body = Encoding.UTF8.GetBytes(json);
            var props = _channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2;

            _channel.BasicPublish(_exchange, routingKey, props, body);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish RabbitMQ message (routingKey={RoutingKey})", routingKey);
            return Task.CompletedTask;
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
            _channel.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true, autoDelete: false);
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
