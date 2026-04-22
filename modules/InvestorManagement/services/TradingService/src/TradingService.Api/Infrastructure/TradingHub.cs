using Microsoft.AspNetCore.SignalR;
using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// SignalR Hub for real-time trading notifications.
/// Clients can subscribe to receive order status updates, venue connection status, and external order synchronization events.
/// </summary>
public class TradingHub : Hub
{
    private const string OrderStatusGroupPrefix = "OrderStatus_";
    private const string VenueStatusGroupPrefix = "VenueStatus_";
    private const string PortfolioGroupPrefix = "Portfolio_";

    /// <summary>
    /// Called when a client connects to the hub.
    /// </summary>
    public override Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        if (httpContext != null)
        {
            var userId = httpContext.User.Identity?.Name ?? "anonymous";
            var connectionId = Context.ConnectionId;

            // Log connection (can be extended to track active users)
            Console.WriteLine($"SignalR client connected: {userId} ({connectionId})");
        }

        return base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects from the hub.
    /// </summary>
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Allows a client to subscribe to real-time updates for a specific order.
    /// </summary>
    public async Task SubscribeToOrder(Guid orderId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{OrderStatusGroupPrefix}{orderId}");
        await Clients.Caller.SendAsync("Subscribed", new { orderId, group = $"{OrderStatusGroupPrefix}{orderId}" });
    }

    /// <summary>
    /// Allows a client to unsubscribe from updates for a specific order.
    /// </summary>
    public async Task UnsubscribeFromOrder(Guid orderId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"{OrderStatusGroupPrefix}{orderId}");
        await Clients.Caller.SendAsync("Unsubscribed", new { orderId });
    }

    /// <summary>
    /// Allows a client to subscribe to real-time updates for a specific venue.
    /// </summary>
    public async Task SubscribeToVenue(Guid venueId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{VenueStatusGroupPrefix}{venueId}");
        await Clients.Caller.SendAsync("SubscribedToVenue", new { venueId, group = $"{VenueStatusGroupPrefix}{venueId}" });
    }

    /// <summary>
    /// Allows a client to unsubscribe from updates for a specific venue.
    /// </summary>
    public async Task UnsubscribeFromVenue(Guid venueId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"{VenueStatusGroupPrefix}{venueId}");
        await Clients.Caller.SendAsync("UnsubscribedFromVenue", new { venueId });
    }

    /// <summary>
    /// Allows a client to subscribe to all updates for a portfolio.
    /// </summary>
    public async Task SubscribeToPortfolio(Guid portfolioId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{PortfolioGroupPrefix}{portfolioId}");
        await Clients.Caller.SendAsync("SubscribedToPortfolio", new { portfolioId, group = $"{PortfolioGroupPrefix}{portfolioId}" });
    }

    /// <summary>
    /// Allows a client to unsubscribe from updates for a portfolio.
    /// </summary>
    public async Task UnsubscribeFromPortfolio(Guid portfolioId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"{PortfolioGroupPrefix}{portfolioId}");
        await Clients.Caller.SendAsync("UnsubscribedFromPortfolio", new { portfolioId });
    }

    /// <summary>
    /// Server-to-client methods (called by backend services)
    /// These are extension methods for the IHubContext<TradingHub>
    /// </summary>
    public static class ServerMethods
    {
        /// <summary>
        /// Notify all clients subscribed to an order about a status update.
        /// </summary>
        public static async Task NotifyOrderStatusUpdate(
            IHubContext<TradingHub> hubContext,
            Guid orderId,
            OrderStatusUpdateDto update,
            string? externalOrderId = null)
        {
            await hubContext.Clients
                .Group($"{OrderStatusGroupPrefix}{orderId}")
                .SendAsync("OrderStatusUpdated", new
                {
                    orderId,
                    updateId = update.UpdateId,
                    status = update.Status,
                    externalStatus = update.ExternalStatus,
                    filledQuantity = update.FilledQuantity,
                    remainingQuantity = update.RemainingQuantity,
                    averagePrice = update.AveragePrice,
                    externalOrderId,
                    receivedAt = update.ReceivedAt,
                    source = update.UpdateSource
                });

            // Also notify the portfolio group if we have the portfolio ID
            // (This would require looking up the order's portfolio, which would be done by the caller)
        }

        /// <summary>
        /// Notify all clients subscribed to a venue about connection status changes.
        /// </summary>
        public static async Task NotifyVenueConnectionStatus(
            IHubContext<TradingHub> hubContext,
            Guid venueId,
            string venueName,
            string connectionStatus,
            string? errorMessage = null,
            DateTimeOffset? lastConnectedAt = null)
        {
            await hubContext.Clients
                .Group($"{VenueStatusGroupPrefix}{venueId}")
                .SendAsync("VenueConnectionStatusChanged", new
                {
                    venueId,
                    venueName,
                    connectionStatus,
                    errorMessage,
                    lastConnectedAt,
                    timestamp = DateTimeOffset.UtcNow
                });
        }

        /// <summary>
        /// Notify all clients subscribed to a venue about external order sync status.
        /// </summary>
        public static async Task NotifyExternalOrderSync(
            IHubContext<TradingHub> hubContext,
            Guid mappingId,
            Guid orderId,
            Guid venueId,
            string externalOrderId,
            string syncStatus,
            string? error = null,
            DateTimeOffset? syncedAt = null)
        {
            await hubContext.Clients
                .Group($"{VenueStatusGroupPrefix}{venueId}")
                .SendAsync("ExternalOrderSyncStatus", new
                {
                    mappingId,
                    orderId,
                    venueId,
                    externalOrderId,
                    syncStatus,
                    error,
                    syncedAt,
                    timestamp = DateTimeOffset.UtcNow
                });

            // Also notify the order group
            await hubContext.Clients
                .Group($"{OrderStatusGroupPrefix}{orderId}")
                .SendAsync("ExternalOrderSyncStatus", new
                {
                    mappingId,
                    orderId,
                    venueId,
                    externalOrderId,
                    syncStatus,
                    error,
                    syncedAt,
                    timestamp = DateTimeOffset.UtcNow
                });
        }

        /// <summary>
        /// Notify all clients subscribed to a portfolio about any trading activity.
        /// </summary>
        public static async Task NotifyPortfolioActivity(
            IHubContext<TradingHub> hubContext,
            Guid portfolioId,
            string activityType,
            object data)
        {
            await hubContext.Clients
                .Group($"{PortfolioGroupPrefix}{portfolioId}")
                .SendAsync("PortfolioActivity", new
                {
                    portfolioId,
                    activityType,
                    data,
                    timestamp = DateTimeOffset.UtcNow
                });
        }
    }
}