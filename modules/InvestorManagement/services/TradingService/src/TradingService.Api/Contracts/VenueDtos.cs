using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VenueType
{
    Mock,
    Rest,
    Fix,
    WebSocket
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConnectionStatus
{
    Disconnected,
    Connected,
    Error,
    Pending
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatusSyncStatus
{
    Pending,
    Synced,
    Failed,
    OutOfSync
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UpdateSource
{
    Venue,
    Manual,
    System,
    Webhook
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VenueAdapterType
{
    MockVenueAdapter,
    RestVenueAdapter,
    FixVenueAdapter,
    WebSocketVenueAdapter
}

// Venue Management DTOs
public sealed record CreateVenueRequest(
    [property: JsonPropertyName("venueName")] string VenueName,
    [property: JsonPropertyName("venueType")] VenueType VenueType,
    [property: JsonPropertyName("baseUrl")] string? BaseUrl,
    [property: JsonPropertyName("apiKey")] string? ApiKey,
    [property: JsonPropertyName("secretKey")] string? SecretKey,
    [property: JsonPropertyName("apiVersion")] string? ApiVersion,
    [property: JsonPropertyName("rateLimitPerMinute")] int RateLimitPerMinute = 60,
    [property: JsonPropertyName("isActive")] bool IsActive = true);

public sealed record UpdateVenueRequest(
    [property: JsonPropertyName("venueName")] string? VenueName,
    [property: JsonPropertyName("venueType")] VenueType? VenueType,
    [property: JsonPropertyName("baseUrl")] string? BaseUrl,
    [property: JsonPropertyName("apiKey")] string? ApiKey,
    [property: JsonPropertyName("secretKey")] string? SecretKey,
    [property: JsonPropertyName("apiVersion")] string? ApiVersion,
    [property: JsonPropertyName("rateLimitPerMinute")] int? RateLimitPerMinute,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("connectionStatus")] ConnectionStatus? ConnectionStatus);

public sealed record VenueDto(
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("venueName")] string VenueName,
    [property: JsonPropertyName("venueType")] VenueType VenueType,
    [property: JsonPropertyName("baseUrl")] string? BaseUrl,
    [property: JsonPropertyName("apiVersion")] string? ApiVersion,
    [property: JsonPropertyName("isActive")] bool IsActive,
    [property: JsonPropertyName("connectionStatus")] ConnectionStatus ConnectionStatus,
    [property: JsonPropertyName("lastConnectedAt")] DateTimeOffset? LastConnectedAt,
    [property: JsonPropertyName("lastErrorAt")] DateTimeOffset? LastErrorAt,
    [property: JsonPropertyName("lastErrorMessage")] string? LastErrorMessage,
    [property: JsonPropertyName("rateLimitPerMinute")] int RateLimitPerMinute,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("createdBy")] string? CreatedBy,
    [property: JsonPropertyName("updatedBy")] string? UpdatedBy);

public sealed record VenueConnectionStatusDto(
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("venueName")] string VenueName,
    [property: JsonPropertyName("connectionStatus")] ConnectionStatus ConnectionStatus,
    [property: JsonPropertyName("lastConnectedAt")] DateTimeOffset? LastConnectedAt,
    [property: JsonPropertyName("lastErrorAt")] DateTimeOffset? LastErrorAt,
    [property: JsonPropertyName("lastErrorMessage")] string? LastErrorMessage,
    [property: JsonPropertyName("isActive")] bool IsActive,
    [property: JsonPropertyName("canConnect")] bool CanConnect,
    [property: JsonPropertyName("recommendedAction")] string? RecommendedAction);

public sealed record TestVenueConnectionRequest(
    [property: JsonPropertyName("testApiCall")] bool TestApiCall = true);

public sealed record TestVenueConnectionResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("connectionStatus")] ConnectionStatus ConnectionStatus,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("responseTimeMs")] long? ResponseTimeMs,
    [property: JsonPropertyName("testedAt")] DateTimeOffset TestedAt);

// External Order Mapping DTOs
public sealed record CreateExternalOrderMappingRequest(
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("externalOrderId")] string ExternalOrderId,
    [property: JsonPropertyName("externalOrderReference")] string? ExternalOrderReference);

public sealed record ExternalOrderMappingDto(
    [property: JsonPropertyName("mappingId")] Guid MappingId,
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("venueName")] string VenueName,
    [property: JsonPropertyName("externalOrderId")] string ExternalOrderId,
    [property: JsonPropertyName("externalOrderReference")] string? ExternalOrderReference,
    [property: JsonPropertyName("statusSyncStatus")] StatusSyncStatus StatusSyncStatus,
    [property: JsonPropertyName("lastSyncedAt")] DateTimeOffset? LastSyncedAt,
    [property: JsonPropertyName("lastSyncError")] string? LastSyncError,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

public sealed record UpdateExternalOrderMappingRequest(
    [property: JsonPropertyName("externalOrderReference")] string? ExternalOrderReference,
    [property: JsonPropertyName("statusSyncStatus")] StatusSyncStatus? StatusSyncStatus);

public sealed record SyncExternalOrderStatusRequest(
    [property: JsonPropertyName("forceSync")] bool ForceSync = false);

public sealed record SyncExternalOrderStatusResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("mappingId")] Guid MappingId,
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("externalOrderId")] string ExternalOrderId,
    [property: JsonPropertyName("statusSyncStatus")] StatusSyncStatus StatusSyncStatus,
    [property: JsonPropertyName("newStatus")] string? NewStatus,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("syncedAt")] DateTimeOffset SyncedAt);

// Order Status Update DTOs
public sealed record OrderStatusUpdateDto(
    [property: JsonPropertyName("updateId")] Guid UpdateId,
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("externalOrderId")] string? ExternalOrderId,
    [property: JsonPropertyName("venueId")] Guid? VenueId,
    [property: JsonPropertyName("venueName")] string? VenueName,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("externalStatus")] string? ExternalStatus,
    [property: JsonPropertyName("statusReason")] string? StatusReason,
    [property: JsonPropertyName("filledQuantity")] decimal? FilledQuantity,
    [property: JsonPropertyName("remainingQuantity")] decimal? RemainingQuantity,
    [property: JsonPropertyName("averagePrice")] decimal? AveragePrice,
    [property: JsonPropertyName("updateSource")] UpdateSource UpdateSource,
    [property: JsonPropertyName("receivedAt")] DateTimeOffset ReceivedAt,
    [property: JsonPropertyName("processedAt")] DateTimeOffset? ProcessedAt,
    [property: JsonPropertyName("processedSuccessfully")] bool? ProcessedSuccessfully,
    [property: JsonPropertyName("errorMessage")] string? ErrorMessage,
    [property: JsonPropertyName("rawUpdateData")] string? RawUpdateData = null);

public sealed record CreateOrderStatusUpdateRequest(
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("externalOrderId")] string? ExternalOrderId,
    [property: JsonPropertyName("venueId")] Guid? VenueId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("externalStatus")] string? ExternalStatus,
    [property: JsonPropertyName("statusReason")] string? StatusReason,
    [property: JsonPropertyName("filledQuantity")] decimal? FilledQuantity,
    [property: JsonPropertyName("remainingQuantity")] decimal? RemainingQuantity,
    [property: JsonPropertyName("averagePrice")] decimal? AveragePrice,
    [property: JsonPropertyName("rawUpdateData")] Dictionary<string, object>? RawUpdateData = null,
    [property: JsonPropertyName("updateSource")] UpdateSource UpdateSource = UpdateSource.Manual);

public sealed record ProcessOrderStatusUpdateRequest(
    [property: JsonPropertyName("updateId")] Guid UpdateId,
    [property: JsonPropertyName("shouldUpdateOrder")] bool ShouldUpdateOrder = true);

public sealed record ProcessOrderStatusUpdateResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("updateId")] Guid UpdateId,
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("oldStatus")] string? OldStatus,
    [property: JsonPropertyName("newStatus")] string NewStatus,
    [property: JsonPropertyName("orderUpdated")] bool OrderUpdated,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("processedAt")] DateTimeOffset ProcessedAt);

// Venue Adapter DTOs
public sealed record CreateVenueAdapterRequest(
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("adapterType")] VenueAdapterType AdapterType,
    [property: JsonPropertyName("configuration")] Dictionary<string, object> Configuration,
    [property: JsonPropertyName("isEnabled")] bool IsEnabled = true);

public sealed record UpdateVenueAdapterRequest(
    [property: JsonPropertyName("adapterType")] VenueAdapterType? AdapterType,
    [property: JsonPropertyName("configuration")] Dictionary<string, object>? Configuration,
    [property: JsonPropertyName("isEnabled")] bool? IsEnabled);

public sealed record VenueAdapterDto(
    [property: JsonPropertyName("adapterId")] Guid AdapterId,
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("venueName")] string VenueName,
    [property: JsonPropertyName("adapterType")] VenueAdapterType AdapterType,
    [property: JsonPropertyName("configuration")] Dictionary<string, object> Configuration,
    [property: JsonPropertyName("isEnabled")] bool IsEnabled,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

// Real-time Communication DTOs
public sealed record OrderStatusNotification(
    [property: JsonPropertyName("notificationId")] Guid NotificationId,
    [property: JsonPropertyName("orderId")] Guid OrderId,
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("oldStatus")] string? OldStatus,
    [property: JsonPropertyName("newStatus")] string NewStatus,
    [property: JsonPropertyName("statusReason")] string? StatusReason,
    [property: JsonPropertyName("filledQuantity")] decimal? FilledQuantity,
    [property: JsonPropertyName("remainingQuantity")] decimal? RemainingQuantity,
    [property: JsonPropertyName("averagePrice")] decimal? AveragePrice,
    [property: JsonPropertyName("venueId")] Guid? VenueId,
    [property: JsonPropertyName("venueName")] string? VenueName,
    [property: JsonPropertyName("updateSource")] UpdateSource UpdateSource,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("isRealTime")] bool IsRealTime);

public sealed record SubscribeToOrderRequest(
    [property: JsonPropertyName("orderIds")] IReadOnlyList<Guid> OrderIds,
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("connectionId")] string ConnectionId);

public sealed record UnsubscribeFromOrderRequest(
    [property: JsonPropertyName("orderIds")] IReadOnlyList<Guid> OrderIds,
    [property: JsonPropertyName("connectionId")] string ConnectionId);

public sealed record OrderSubscriptionStatus(
    [property: JsonPropertyName("connectionId")] string ConnectionId,
    [property: JsonPropertyName("subscribedOrderIds")] IReadOnlyList<Guid> SubscribedOrderIds,
    [property: JsonPropertyName("subscribedPortfolioId")] Guid? SubscribedPortfolioId,
    [property: JsonPropertyName("subscriptionStartedAt")] DateTimeOffset SubscriptionStartedAt,
    [property: JsonPropertyName("lastNotificationAt")] DateTimeOffset? LastNotificationAt);

// Query DTOs
public sealed record VenueQuery(
    [property: JsonPropertyName("venueType")] VenueType? VenueType,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("connectionStatus")] ConnectionStatus? ConnectionStatus,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record ExternalOrderMappingQuery(
    [property: JsonPropertyName("orderId")] Guid? OrderId,
    [property: JsonPropertyName("venueId")] Guid? VenueId,
    [property: JsonPropertyName("statusSyncStatus")] StatusSyncStatus? StatusSyncStatus,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record OrderStatusUpdateQuery(
    [property: JsonPropertyName("orderId")] Guid? OrderId,
    [property: JsonPropertyName("venueId")] Guid? VenueId,
    [property: JsonPropertyName("updateSource")] UpdateSource? UpdateSource,
    [property: JsonPropertyName("from")] DateTimeOffset? From,
    [property: JsonPropertyName("to")] DateTimeOffset? To,
    [property: JsonPropertyName("processedSuccessfully")] bool? ProcessedSuccessfully,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

// Webhook/Integration DTOs
public sealed record VenueWebhookNotification(
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("externalOrderId")] string ExternalOrderId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("filledQuantity")] decimal? FilledQuantity,
    [property: JsonPropertyName("remainingQuantity")] decimal? RemainingQuantity,
    [property: JsonPropertyName("averagePrice")] decimal? AveragePrice,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("signature")] string? Signature,
    [property: JsonPropertyName("rawPayload")] Dictionary<string, object> RawPayload);

public sealed record ValidateWebhookRequest(
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("payload")] Dictionary<string, object> Payload,
    [property: JsonPropertyName("signature")] string? Signature,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp);

public sealed record ValidateWebhookResponse(
    [property: JsonPropertyName("isValid")] bool IsValid,
    [property: JsonPropertyName("venueId")] Guid VenueId,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("validatedAt")] DateTimeOffset ValidatedAt);

// Batch Operations DTOs
public sealed record BatchSyncExternalOrdersRequest(
    [property: JsonPropertyName("mappingIds")] IReadOnlyList<Guid> MappingIds,
    [property: JsonPropertyName("forceSync")] bool ForceSync = false);

public sealed record BatchSyncExternalOrdersResponse(
    [property: JsonPropertyName("totalProcessed")] int TotalProcessed,
    [property: JsonPropertyName("successful")] int Successful,
    [property: JsonPropertyName("failed")] int Failed,
    [property: JsonPropertyName("results")] IReadOnlyList<SyncExternalOrderStatusResponse> Results,
    [property: JsonPropertyName("startedAt")] DateTimeOffset StartedAt,
    [property: JsonPropertyName("completedAt")] DateTimeOffset CompletedAt);