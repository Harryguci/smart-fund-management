using System.Text.Json;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ETLPipelineService.Loaders;

public class CacheWarmer : ILoader<TickerFeature>
{
    private readonly IDatabase _redisDb;
    private readonly ILogger<CacheWarmer> _logger;
    private readonly TimeSpan _expiry = TimeSpan.FromDays(7);

    public CacheWarmer(IConnectionMultiplexer redis, ILogger<CacheWarmer> logger)
    {
        _redisDb = redis.GetDatabase();
        _logger = logger;
    }

    public async Task LoadAsync(TickerFeature data, CancellationToken ct = default)
    {
        var key = $"features:{data.Key.Ticker}";
        var value = JsonSerializer.Serialize(data);

        await _redisDb.StringSetAsync(key, value, _expiry);
        
        // Also update a global 'latest' key for the ticker if this is the most recent date
        // (Simplified logic for now)
        await _redisDb.HashSetAsync("features:latest", data.Key.Ticker, value);
    }
}
