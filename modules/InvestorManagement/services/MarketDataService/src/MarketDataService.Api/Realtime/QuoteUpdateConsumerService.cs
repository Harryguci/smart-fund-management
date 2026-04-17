using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MarketDataService.Api.Realtime
{
    public class QuoteUpdateConsumerService : BackgroundService
    {
        private readonly ILogger<QuoteUpdateConsumerService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly ConnectionFactory _connectionFactory;
        private IConnection? _connection;
        private IModel? _channel;
        private const string ExchangeName = "SFMS.MarketData";
        private const string QueueName = "market.quote.updated.realtime.bridge";

        public QuoteUpdateConsumerService(
            ILogger<QuoteUpdateConsumerService> logger,
            IServiceProvider serviceProvider,
            ConnectionFactory connectionFactory)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _connectionFactory = connectionFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("QuoteUpdateConsumerService is starting.");
            
            // Check if RabbitMQ is configured
            if (string.IsNullOrEmpty(_connectionFactory.HostName))
            {
                _logger.LogWarning("RabbitMQ host is not configured. QuoteUpdateConsumerService will not start.");
                return;
            }
            
            await InitializeRabbitMq(stoppingToken);
            
            while (!stoppingToken.IsCancellationRequested)
            {
                if (_connection?.IsOpen != true || _channel?.IsOpen != true)
                {
                    _logger.LogWarning("RabbitMQ connection is closed. Attempting to reconnect...");
                    await Task.Delay(5000, stoppingToken);
                    await InitializeRabbitMq(stoppingToken);
                }
                
                await Task.Delay(1000, stoppingToken);
            }
            
            _logger.LogInformation("QuoteUpdateConsumerService is stopping.");
        }

        private async Task InitializeRabbitMq(CancellationToken cancellationToken)
        {
            try
            {
                _connection = _connectionFactory.CreateConnection();
                _channel = _connection.CreateModel();
                
                // Declare the exchange (should already exist from publisher)
                _channel.ExchangeDeclare(exchange: ExchangeName, type: ExchangeType.Topic, durable: true);
                
                // Declare a queue for this service
                _channel.QueueDeclare(
                    queue: QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);
                
                // Bind to all quote updates (routing key pattern: market.quote.updated.*)
                _channel.QueueBind(
                    queue: QueueName,
                    exchange: ExchangeName,
                    routingKey: "market.quote.updated.#");
                
                // Set up consumer
                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.Received += async (model, ea) =>
                {
                    try
                    {
                        await ProcessMessage(ea, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing RabbitMQ message");
                    }
                };
                
                _channel.BasicConsume(
                    queue: QueueName,
                    autoAck: false,
                    consumer: consumer);
                
                _logger.LogInformation("RabbitMQ consumer initialized for exchange {ExchangeName}", ExchangeName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize RabbitMQ consumer");
                throw;
            }
        }

        private async Task ProcessMessage(BasicDeliverEventArgs ea, CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<MarketQuoteHub>>();
            
            var body = ea.Body.ToArray();
            QuoteUpdateMessage? message;
            
            try
            {
                using var jsonDoc = JsonDocument.Parse(body);
                var root = jsonDoc.RootElement;
                
                message = new QuoteUpdateMessage
                {
                    Symbol = root.GetProperty("Symbol").GetString() ?? string.Empty,
                    Currency = root.TryGetProperty("Currency", out var currency) ? currency.GetString() ?? "USD" : "USD",
                    LastPrice = root.GetProperty("LastPrice").GetDecimal(),
                    Bid = root.TryGetProperty("Bid", out var bid) && bid.ValueKind != JsonValueKind.Null ? bid.GetDecimal() : null,
                    Ask = root.TryGetProperty("Ask", out var ask) && ask.ValueKind != JsonValueKind.Null ? ask.GetDecimal() : null,
                    Volume = root.TryGetProperty("Volume", out var vol) && vol.ValueKind != JsonValueKind.Null ? vol.GetDecimal() : 0,
                    TsUtc = root.GetProperty("TsUtc").GetDateTime(),
                    ProviderTsUtc = root.TryGetProperty("ProviderTsUtc", out var provTs) && provTs.ValueKind != JsonValueKind.Null ? provTs.GetDateTime() : null,
                    Provider = root.TryGetProperty("Provider", out var provider) ? provider.GetString() ?? string.Empty : string.Empty,
                    Sequence = root.TryGetProperty("Sequence", out var seq) && seq.ValueKind != JsonValueKind.Null ? seq.GetInt64() : null,
                    IngestedAt = root.TryGetProperty("IngestedAt", out var ingested) ? ingested.GetDateTime() : DateTime.UtcNow,
                    IngestId = root.TryGetProperty("IngestId", out var ingestId) ? ingestId.GetGuid() : Guid.Empty
                };
                
                // Compute change if previous close is available
                message.Change = 0;
                message.ChangePercent = 0;
                message.PreviousClose = null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize quote update message");
                _channel?.BasicAck(ea.DeliveryTag, false);
                return;
            }
            
            // Get connections subscribed to this symbol
            var connections = MarketQuoteHub.GetConnectionsForSymbol(message.Symbol);
            
            if (connections.Count > 0)
            {
                _logger.LogDebug("Broadcasting quote update for {Symbol} to {Count} SignalR connections", 
                    message.Symbol, connections.Count);
                
                await hubContext.Clients.Clients(connections).SendAsync("QuoteUpdated", message, cancellationToken);
            }
            else
            {
                _logger.LogTrace("No active SignalR subscriptions for symbol {Symbol}", message.Symbol);
            }
            
            // Acknowledge the message
            _channel?.BasicAck(ea.DeliveryTag, false);
        }

        public override void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            base.Dispose();
        }
    }

    public class QuoteUpdateMessage
    {
        public string Symbol { get; set; } = string.Empty;
        public string Currency { get; set; } = "USD";
        public decimal LastPrice { get; set; }
        public decimal? Bid { get; set; }
        public decimal? Ask { get; set; }
        public decimal? Volume { get; set; }
        public DateTime TsUtc { get; set; }
        public DateTime? ProviderTsUtc { get; set; }
        public string Provider { get; set; } = string.Empty;
        public long? Sequence { get; set; }
        public DateTime IngestedAt { get; set; }
        public Guid IngestId { get; set; }
        
        // Computed fields for convenience
        public decimal Change { get; set; }
        public decimal ChangePercent { get; set; }
        public decimal? PreviousClose { get; set; }
    }
}
