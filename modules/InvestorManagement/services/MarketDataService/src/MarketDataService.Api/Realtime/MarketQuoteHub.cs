using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace MarketDataService.Api.Realtime
{
    public class MarketQuoteHub : Hub
    {
        private static readonly ConcurrentDictionary<string, HashSet<string>> _symbolSubscriptions = new();
        private static readonly ConcurrentDictionary<string, string> _connectionUserMap = new();
        private readonly ILogger<MarketQuoteHub> _logger;
        private readonly RealtimeMetrics _metrics;

        public MarketQuoteHub(ILogger<MarketQuoteHub> logger, RealtimeMetrics metrics)
        {
            _logger = logger;
            _metrics = metrics;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            var connectionId = Context.ConnectionId;
            
            _connectionUserMap[connectionId] = userId;
            _metrics.IncrementConnections();
            
            _logger.LogInformation("Client connected: {ConnectionId} (User: {UserId})", connectionId, userId);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var connectionId = Context.ConnectionId;
            
            // Remove all subscriptions for this connection
            foreach (var kvp in _symbolSubscriptions)
            {
                kvp.Value.Remove(connectionId);
                if (kvp.Value.Count == 0)
                {
                    _symbolSubscriptions.TryRemove(kvp.Key, out _);
                }
            }
            
            _connectionUserMap.TryRemove(connectionId, out _);
            _metrics.DecrementConnections();
            
            _logger.LogInformation("Client disconnected: {ConnectionId}", connectionId);
            await base.OnDisconnectedAsync(exception);
        }

        public async Task SubscribeToSymbols(string[] symbols)
        {
            var connectionId = Context.ConnectionId;
            
            foreach (var symbol in symbols)
            {
                var normalizedSymbol = symbol.ToUpperInvariant();
                var subscriptionSet = _symbolSubscriptions.GetOrAdd(normalizedSymbol, _ => new HashSet<string>());
                subscriptionSet.Add(connectionId);
                _metrics.IncrementSubscriptions(normalizedSymbol);
                
                _logger.LogDebug("Connection {ConnectionId} subscribed to {Symbol}", connectionId, normalizedSymbol);
            }
            
            await Clients.Caller.SendAsync("SubscriptionConfirmed", symbols);
        }

        public async Task UnsubscribeFromSymbols(string[] symbols)
        {
            var connectionId = Context.ConnectionId;
            
            foreach (var symbol in symbols)
            {
                var normalizedSymbol = symbol.ToUpperInvariant();
                if (_symbolSubscriptions.TryGetValue(normalizedSymbol, out var subscriptionSet))
                {
                    subscriptionSet.Remove(connectionId);
                    _metrics.DecrementSubscriptions(normalizedSymbol);
                    if (subscriptionSet.Count == 0)
                    {
                        _symbolSubscriptions.TryRemove(normalizedSymbol, out _);
                    }
                    
                    _logger.LogDebug("Connection {ConnectionId} unsubscribed from {Symbol}", connectionId, normalizedSymbol);
                }
            }
            
            await Clients.Caller.SendAsync("UnsubscriptionConfirmed", symbols);
        }

        public static IReadOnlyList<string> GetConnectionsForSymbol(string symbol)
        {
            var normalizedSymbol = symbol.ToUpperInvariant();
            if (_symbolSubscriptions.TryGetValue(normalizedSymbol, out var connections))
            {
                return connections.ToList();
            }
            return new List<string>();
        }
    }
}
