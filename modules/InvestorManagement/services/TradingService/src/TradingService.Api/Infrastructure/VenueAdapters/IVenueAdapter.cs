using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure.VenueAdapters;

/// <summary>
/// Interface for venue adapters that handle communication with external trading venues.
/// </summary>
public interface IVenueAdapter
{
    /// <summary>
    /// Gets the adapter type.
    /// </summary>
    VenueAdapterType AdapterType { get; }

    /// <summary>
    /// Gets the venue ID this adapter is associated with.
    /// </summary>
    Guid VenueId { get; }

    /// <summary>
    /// Gets whether the adapter is enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Tests connection to the venue.
    /// </summary>
    Task<TestVenueConnectionResponse> TestConnectionAsync(CancellationToken ct);

    /// <summary>
    /// Gets the current connection status.
    /// </summary>
    Task<ConnectionStatus> GetConnectionStatusAsync(CancellationToken ct);

    /// <summary>
    /// Submits an order to the venue.
    /// </summary>
    Task<ExternalOrderSubmissionResponse> SubmitOrderAsync(
        Guid orderId,
        string symbol,
        decimal quantity,
        string side, // "BUY" or "SELL"
        string orderType, // "MARKET", "LIMIT"
        decimal? limitPrice,
        CancellationToken ct);

    /// <summary>
    /// Cancels an order at the venue.
    /// </summary>
    Task<ExternalOrderCancellationResponse> CancelOrderAsync(
        string externalOrderId,
        CancellationToken ct);

    /// <summary>
    /// Gets the current status of an order at the venue.
    /// </summary>
    Task<ExternalOrderStatusResponse> GetOrderStatusAsync(
        string externalOrderId,
        CancellationToken ct);

    /// <summary>
    /// Polls for order status updates from the venue.
    /// </summary>
    Task<IReadOnlyList<OrderStatusUpdateDto>> PollOrderStatusUpdatesAsync(
        DateTimeOffset? since,
        CancellationToken ct);

    /// <summary>
    /// Validates a webhook notification from the venue.
    /// </summary>
    Task<bool> ValidateWebhookAsync(
        Dictionary<string, object> payload,
        string? signature,
        DateTimeOffset timestamp,
        CancellationToken ct);

    /// <summary>
    /// Processes a webhook notification from the venue.
    /// </summary>
    Task<OrderStatusUpdateDto> ProcessWebhookAsync(
        VenueWebhookNotification notification,
        CancellationToken ct);
}

/// <summary>
/// Response from submitting an order to a venue.
/// </summary>
public sealed record ExternalOrderSubmissionResponse(
    bool Success,
    string ExternalOrderId,
    string? ErrorMessage,
    DateTimeOffset SubmittedAt);

/// <summary>
/// Response from cancelling an order at a venue.
/// </summary>
public sealed record ExternalOrderCancellationResponse(
    bool Success,
    string? ErrorMessage,
    DateTimeOffset CancelledAt);

/// <summary>
/// Response from getting order status from a venue.
/// </summary>
public sealed record ExternalOrderStatusResponse(
    string ExternalOrderId,
    string Status,
    decimal? FilledQuantity,
    decimal? RemainingQuantity,
    decimal? AveragePrice,
    string? StatusReason,
    DateTimeOffset LastUpdated);