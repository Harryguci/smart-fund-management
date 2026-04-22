using System.Text.Json;
using Microsoft.Extensions.Logging;
using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure.VenueAdapters;

/// <summary>
/// Mock venue adapter for development and testing purposes.
/// Simulates a trading venue with realistic delays and status updates.
/// </summary>
public sealed class MockVenueAdapter : IVenueAdapter
{
    private readonly ILogger<MockVenueAdapter> _logger;
    private readonly Random _random = new();
    private readonly Dictionary<string, MockOrder> _mockOrders = new();
    private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;
    private DateTimeOffset? _lastConnectedAt;

    public VenueAdapterType AdapterType => VenueAdapterType.MockVenueAdapter;
    public Guid VenueId { get; }
    public bool IsEnabled { get; private set; }

    public MockVenueAdapter(Guid venueId, ILogger<MockVenueAdapter> logger)
    {
        VenueId = venueId;
        _logger = logger;
        IsEnabled = true;
    }

    public Task<TestVenueConnectionResponse> TestConnectionAsync(CancellationToken ct)
    {
        _logger.LogInformation("Testing connection to mock venue {VenueId}", VenueId);

        // Simulate network delay
        var delay = _random.Next(50, 300);
        Task.Delay(delay, ct).Wait(ct);

        var success = _random.Next(100) > 10; // 90% success rate
        var connectionStatus = success ? ConnectionStatus.Connected : ConnectionStatus.Error;

        if (success)
        {
            _connectionStatus = ConnectionStatus.Connected;
            _lastConnectedAt = DateTimeOffset.UtcNow;
        }

        return Task.FromResult(new TestVenueConnectionResponse(
            Success: success,
            ConnectionStatus: connectionStatus,
            Message: success ? "Successfully connected to mock venue" : "Failed to connect to mock venue",
            ResponseTimeMs: delay,
            TestedAt: DateTimeOffset.UtcNow
        ));
    }

    public Task<ConnectionStatus> GetConnectionStatusAsync(CancellationToken ct)
    {
        // Randomly change connection status for realism
        if (_random.Next(100) < 5) // 5% chance of disconnection
        {
            _connectionStatus = ConnectionStatus.Error;
        }
        else if (_random.Next(100) < 10 && _connectionStatus == ConnectionStatus.Error) // 10% chance of reconnection
        {
            _connectionStatus = ConnectionStatus.Connected;
            _lastConnectedAt = DateTimeOffset.UtcNow;
        }

        return Task.FromResult(_connectionStatus);
    }

    public async Task<ExternalOrderSubmissionResponse> SubmitOrderAsync(
        Guid orderId,
        string symbol,
        decimal quantity,
        string side,
        string orderType,
        decimal? limitPrice,
        CancellationToken ct)
    {
        _logger.LogInformation("Submitting order {OrderId} to mock venue {VenueId}: {Side} {Quantity} {Symbol} @ {LimitPrice}",
            orderId, VenueId, side, quantity, symbol, limitPrice);

        // Simulate processing delay
        await Task.Delay(_random.Next(100, 500), ct);

        // Simulate occasional failures
        if (_random.Next(100) < 3) // 3% failure rate
        {
            return new ExternalOrderSubmissionResponse(
                Success: false,
                ExternalOrderId: string.Empty,
                ErrorMessage: "Mock venue rejected order: insufficient liquidity",
                SubmittedAt: DateTimeOffset.UtcNow
            );
        }

        var externalOrderId = $"MOCK-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{_random.Next(10000, 99999)}";

        // Create mock order
        var mockOrder = new MockOrder
        {
            ExternalOrderId = externalOrderId,
            Symbol = symbol,
            Quantity = quantity,
            Side = side,
            OrderType = orderType,
            LimitPrice = limitPrice,
            Status = "PENDING",
            FilledQuantity = 0,
            AveragePrice = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastUpdated = DateTimeOffset.UtcNow
        };

        _mockOrders[externalOrderId] = mockOrder;

        // Simulate order processing in background
        _ = ProcessOrderAsync(externalOrderId, ct);

        return new ExternalOrderSubmissionResponse(
            Success: true,
            ExternalOrderId: externalOrderId,
            ErrorMessage: null,
            SubmittedAt: DateTimeOffset.UtcNow
        );
    }

    public Task<ExternalOrderCancellationResponse> CancelOrderAsync(
        string externalOrderId,
        CancellationToken ct)
    {
        _logger.LogInformation("Cancelling order {ExternalOrderId} at mock venue {VenueId}", externalOrderId, VenueId);

        if (!_mockOrders.TryGetValue(externalOrderId, out var order))
        {
            return Task.FromResult(new ExternalOrderCancellationResponse(
                Success: false,
                ErrorMessage: $"Order {externalOrderId} not found",
                CancelledAt: DateTimeOffset.UtcNow
            ));
        }

        if (order.Status == "FILLED" || order.Status == "CANCELLED")
        {
            return Task.FromResult(new ExternalOrderCancellationResponse(
                Success: false,
                ErrorMessage: $"Order {externalOrderId} cannot be cancelled in status {order.Status}",
                CancelledAt: DateTimeOffset.UtcNow
            ));
        }

        order.Status = "CANCELLED";
        order.LastUpdated = DateTimeOffset.UtcNow;

        return Task.FromResult(new ExternalOrderCancellationResponse(
            Success: true,
            ErrorMessage: null,
            CancelledAt: DateTimeOffset.UtcNow
        ));
    }

    public Task<ExternalOrderStatusResponse> GetOrderStatusAsync(
        string externalOrderId,
        CancellationToken ct)
    {
        if (!_mockOrders.TryGetValue(externalOrderId, out var order))
        {
            throw new InvalidOperationException($"Order {externalOrderId} not found");
        }

        return Task.FromResult(new ExternalOrderStatusResponse(
            ExternalOrderId: externalOrderId,
            Status: order.Status,
            FilledQuantity: order.FilledQuantity,
            RemainingQuantity: order.Quantity - order.FilledQuantity,
            AveragePrice: order.AveragePrice,
            StatusReason: null,
            LastUpdated: order.LastUpdated
        ));
    }

    public Task<IReadOnlyList<OrderStatusUpdateDto>> PollOrderStatusUpdatesAsync(
        DateTimeOffset? since,
        CancellationToken ct)
    {
        var updates = new List<OrderStatusUpdateDto>();
        var cutoff = since ?? DateTimeOffset.UtcNow.AddMinutes(-5);

        foreach (var order in _mockOrders.Values)
        {
            if (order.LastUpdated > cutoff)
            {
                updates.Add(new OrderStatusUpdateDto(
                    UpdateId: Guid.NewGuid(),
                    OrderId: Guid.Empty, // This would be mapped by the repository
                    ExternalOrderId: order.ExternalOrderId,
                    VenueId: VenueId,
                    VenueName: null,
                    Status: order.Status,
                    ExternalStatus: order.Status,
                    StatusReason: null,
                    FilledQuantity: order.FilledQuantity,
                    RemainingQuantity: order.Quantity - order.FilledQuantity,
                    AveragePrice: order.AveragePrice,
                    UpdateSource: UpdateSource.Venue,
                    ReceivedAt: order.LastUpdated,
                    ProcessedAt: null,
                    ProcessedSuccessfully: null,
                    ErrorMessage: null,
                    RawUpdateData: JsonSerializer.Serialize(new
                    {
                        order.ExternalOrderId,
                        order.Status,
                        order.FilledQuantity,
                        order.AveragePrice
                    })
                ));
            }
        }

        return Task.FromResult<IReadOnlyList<OrderStatusUpdateDto>>(updates);
    }

    public Task<bool> ValidateWebhookAsync(
        Dictionary<string, object> payload,
        string? signature,
        DateTimeOffset timestamp,
        CancellationToken ct)
    {
        // Mock validation always succeeds
        return Task.FromResult(true);
    }

    public Task<OrderStatusUpdateDto> ProcessWebhookAsync(
        VenueWebhookNotification notification,
        CancellationToken ct)
    {
        _logger.LogInformation("Processing webhook for order {ExternalOrderId} at mock venue {VenueId}",
            notification.ExternalOrderId, VenueId);

        // Create an update from the webhook
        var update = new OrderStatusUpdateDto(
            UpdateId: Guid.NewGuid(),
            OrderId: Guid.Empty, // This would be mapped by the repository
            ExternalOrderId: notification.ExternalOrderId,
            VenueId: VenueId,
            VenueName: null,
            Status: notification.Status,
            ExternalStatus: notification.Status,
            StatusReason: null,
            FilledQuantity: notification.FilledQuantity,
            RemainingQuantity: notification.RemainingQuantity,
            AveragePrice: notification.AveragePrice,
            UpdateSource: UpdateSource.Webhook,
            ReceivedAt: notification.Timestamp,
            ProcessedAt: null,
            ProcessedSuccessfully: null,
            ErrorMessage: null,
            RawUpdateData: JsonSerializer.Serialize(notification.RawPayload)
        );

        return Task.FromResult(update);
    }

    private async Task ProcessOrderAsync(string externalOrderId, CancellationToken ct)
    {
        if (!_mockOrders.TryGetValue(externalOrderId, out var order))
            return;

        // Simulate order execution over time
        var totalDelay = _random.Next(1000, 5000); // 1-5 seconds total
        var steps = _random.Next(2, 5); // 2-5 partial fills

        for (int i = 0; i < steps; i++)
        {
            await Task.Delay(totalDelay / steps, ct);

            if (order.Status == "CANCELLED")
                break;

            var fillRatio = (decimal)_random.NextDouble() * (1.0m / steps);
            var fillQuantity = Math.Min(order.Quantity - order.FilledQuantity, order.Quantity * fillRatio);

            if (fillQuantity > 0)
            {
                order.FilledQuantity += fillQuantity;
                order.AveragePrice = order.AveragePrice.HasValue
                    ? (order.AveragePrice * (order.FilledQuantity - fillQuantity) + GetMockPrice(order.Symbol) * fillQuantity) / order.FilledQuantity
                    : GetMockPrice(order.Symbol);

                if (Math.Abs(order.FilledQuantity - order.Quantity) < 0.0001m)
                {
                    order.Status = "FILLED";
                }
                else
                {
                    order.Status = "PARTIALLY_FILLED";
                }

                order.LastUpdated = DateTimeOffset.UtcNow;
            }
        }

        if (order.Status != "FILLED" && order.Status != "CANCELLED")
        {
            order.Status = "REJECTED";
            order.LastUpdated = DateTimeOffset.UtcNow;
        }
    }

    private decimal GetMockPrice(string symbol)
    {
        // Generate a realistic mock price based on symbol
        var basePrice = symbol.ToUpperInvariant() switch
        {
            "AAPL" => 175.50m,
            "MSFT" => 420.75m,
            "GOOGL" => 150.25m,
            "AMZN" => 180.80m,
            "TSLA" => 250.30m,
            _ => 100.00m
        };

        // Add some random variation
        var variation = (decimal)(_random.NextDouble() * 0.02 - 0.01); // ±1%
        return basePrice * (1 + variation);
    }

    private class MockOrder
    {
        public string ExternalOrderId { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string Side { get; set; } = string.Empty;
        public string OrderType { get; set; } = string.Empty;
        public decimal? LimitPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FilledQuantity { get; set; }
        public decimal? AveragePrice { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset LastUpdated { get; set; }
    }
}