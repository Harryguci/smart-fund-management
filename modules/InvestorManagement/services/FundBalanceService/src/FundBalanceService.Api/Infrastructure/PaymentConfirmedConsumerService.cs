using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class PaymentConfirmedConsumerService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = PaymentEventJsonSerializerOptions.Options;

    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PaymentConfirmedConsumerService> _logger;

    private IConnection? _connection;
    private IModel? _channel;

    public PaymentConfirmedConsumerService(
        IConfiguration configuration,
        IServiceProvider serviceProvider,
        ILogger<PaymentConfirmedConsumerService> logger)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var section = _configuration.GetSection("PaymentEvents");
        var host = section["Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation("PaymentEvents RabbitMQ is not configured. Consumer is disabled.");
            return Task.CompletedTask;
        }

        var exchange = section["Exchange"] ?? "SFMS.Payments";
        var queue = section["Queue"] ?? "sfms.fundbalance.payment_confirmed";
        var routingKey = section["RoutingKey"] ?? "payments.deposit.confirmed";

        var factory = new ConnectionFactory
        {
            HostName = host,
            Port = section.GetValue<int?>("Port") ?? 5672,
            VirtualHost = section["VirtualHost"] ?? "/",
            UserName = section["Username"] ?? "guest",
            Password = section["Password"] ?? "guest",
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queue, exchange, routingKey);
        _channel.BasicQos(0, 1, false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var body = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = JsonSerializer.Deserialize<PaymentConfirmedEvent>(body, JsonOptions);
                if (evt is null)
                {
                    _channel.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                using var scope = _serviceProvider.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<PaymentCreditRepository>();
                await repo.ApplyCreditAsync(evt, stoppingToken);
                _logger.LogInformation(
                    "Wallet credit applied for transaction {TransactionId} investor {InvestorId}",
                    evt.TransactionId,
                    evt.InvestorId);
                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to process payment confirmed message.");
                _channel?.BasicNack(ea.DeliveryTag, false, requeue: true);
            }
        };

        _channel.BasicConsume(queue, autoAck: false, consumer);
        _logger.LogInformation("Payment confirmed consumer started on queue {Queue}.", queue);
        return Task.CompletedTask;
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            _channel?.Close();
            _connection?.Close();
        }
        catch
        {
            // best effort
        }
        finally
        {
            _channel?.Dispose();
            _connection?.Dispose();
        }

        return base.StopAsync(cancellationToken);
    }
}
