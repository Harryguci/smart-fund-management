using System;
using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace MarketDataService.Api.Realtime
{
    public class RealtimeMetrics
    {
        private readonly ILogger<RealtimeMetrics> _logger;
        
        private long _totalMessagesReceived;
        private long _totalMessagesBroadcast;
        private long _totalConnections;
        private long _totalSubscriptions;
        private readonly ConcurrentDictionary<string, long> _symbolSubscriptionCounts = new();
        
        public RealtimeMetrics(ILogger<RealtimeMetrics> logger)
        {
            _logger = logger;
        }
        
        public void IncrementMessagesReceived()
        {
            Interlocked.Increment(ref _totalMessagesReceived);
        }
        
        public void IncrementMessagesBroadcast(int count)
        {
            Interlocked.Add(ref _totalMessagesBroadcast, count);
        }
        
        public void IncrementConnections()
        {
            Interlocked.Increment(ref _totalConnections);
        }
        
        public void DecrementConnections()
        {
            Interlocked.Decrement(ref _totalConnections);
        }
        
        public void IncrementSubscriptions(string symbol, int count = 1)
        {
            Interlocked.Add(ref _totalSubscriptions, count);
            _symbolSubscriptionCounts.AddOrUpdate(symbol, count, (_, existing) => existing + count);
        }
        
        public void DecrementSubscriptions(string symbol, int count = 1)
        {
            Interlocked.Add(ref _totalSubscriptions, -count);
            _symbolSubscriptionCounts.AddOrUpdate(symbol, 0, (_, existing) => Math.Max(0, existing - count));
        }
        
        public RealtimeMetricsSnapshot GetSnapshot()
        {
            return new RealtimeMetricsSnapshot
            {
                TotalMessagesReceived = Interlocked.Read(ref _totalMessagesReceived),
                TotalMessagesBroadcast = Interlocked.Read(ref _totalMessagesBroadcast),
                ActiveConnections = Interlocked.Read(ref _totalConnections),
                TotalSubscriptions = Interlocked.Read(ref _totalSubscriptions),
                Timestamp = DateTime.UtcNow
            };
        }
        
        public void LogMetrics()
        {
            var snapshot = GetSnapshot();
            _logger.LogInformation(
                "Realtime metrics: Connections={Connections}, Subscriptions={Subscriptions}, MessagesReceived={Received}, MessagesBroadcast={Broadcast}",
                snapshot.ActiveConnections,
                snapshot.TotalSubscriptions,
                snapshot.TotalMessagesReceived,
                snapshot.TotalMessagesBroadcast);
        }
    }
    
    public class RealtimeMetricsSnapshot
    {
        public long TotalMessagesReceived { get; set; }
        public long TotalMessagesBroadcast { get; set; }
        public long ActiveConnections { get; set; }
        public long TotalSubscriptions { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
