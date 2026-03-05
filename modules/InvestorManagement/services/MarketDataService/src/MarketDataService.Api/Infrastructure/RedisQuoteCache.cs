using System.Text.Json;
using StackExchange.Redis;

namespace MarketDataService.Api.Infrastructure;

internal sealed class RedisQuoteCache : IQuoteCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _redis;

    public RedisQuoteCache(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<NormalizedQuote?> GetLatestAsync(string symbol, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = GetKey(symbol);
        var value = await db.StringGetAsync(key);
        if (value.IsNullOrEmpty) return null;

        try
        {
            return JsonSerializer.Deserialize<NormalizedQuote>(value.ToString(), JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task SetLatestAsync(NormalizedQuote quote, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = GetKey(quote.Symbol);
        var json = JsonSerializer.Serialize(quote, JsonOptions);
        await db.StringSetAsync(key, json);
    }

    private static string GetKey(string symbol) => $"quote:{symbol.ToUpperInvariant()}";
}

