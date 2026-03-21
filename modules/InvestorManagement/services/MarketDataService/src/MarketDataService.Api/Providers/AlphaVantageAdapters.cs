using System.Globalization;
using System.Text.Json;

namespace MarketDataService.Api.Providers;

internal interface IAlphaVantageGlobalQuoteAdapter
{
    ProviderQuote? Adapt(JsonElement rootElement);
}

internal interface IAlphaVantageBulkQuotesAdapter
{
    IReadOnlyList<ProviderQuote> Adapt(JsonElement rootElement);
}

internal sealed class AlphaVantageGlobalQuoteAdapter : IAlphaVantageGlobalQuoteAdapter
{
    public ProviderQuote? Adapt(JsonElement rootElement)
    {
        if (!rootElement.TryGetProperty("Global Quote", out var quoteObj)
            || quoteObj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var symbol = ReadString(quoteObj, "01. symbol", "symbol");
        if (string.IsNullOrWhiteSpace(symbol)) return null;

        var price = ReadDecimal(quoteObj, "05. price", "price");
        if (price is null) return null;

        var volume = ReadLong(quoteObj, "06. volume", "volume");
        var providerTs = ReadDateOnly(quoteObj, "07. latest trading day");

        return new ProviderQuote(
            Symbol: symbol.Trim().ToUpperInvariant(),
            LastPrice: price.Value,
            ProviderTsUtc: providerTs,
            Bid: null,
            Ask: null,
            Volume: volume,
            Currency: "USD",
            Sequence: null);
    }

    private static string? ReadString(JsonElement obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (obj.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            {
                var text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
        }

        return null;
    }

    private static decimal? ReadDecimal(JsonElement obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!obj.TryGetProperty(key, out var value)) continue;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && decimal.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static long? ReadLong(JsonElement obj, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!obj.TryGetProperty(key, out var value)) continue;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && long.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static DateTimeOffset? ReadDateOnly(JsonElement obj, string key)
    {
        if (!obj.TryGetProperty(key, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var raw = value.GetString();
        if (string.IsNullOrWhiteSpace(raw)) return null;

        if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        return null;
    }
}

internal sealed class AlphaVantageBulkQuotesAdapter : IAlphaVantageBulkQuotesAdapter
{
    public IReadOnlyList<ProviderQuote> Adapt(JsonElement rootElement)
    {
        if (!rootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<ProviderQuote>();
        }

        var results = new List<ProviderQuote>();
        foreach (var row in data.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object) continue;

            var symbol = TryGetString(row, "symbol");
            if (string.IsNullOrWhiteSpace(symbol)) continue;

            var price = TryGetDecimal(row, "price");
            if (price is null) continue;

            var volume = TryGetLong(row, "volume");
            var timestamp = TryGetDateTimeOffset(row, "timestamp");
            results.Add(new ProviderQuote(
                Symbol: symbol.Trim().ToUpperInvariant(),
                LastPrice: price.Value,
                ProviderTsUtc: timestamp,
                Bid: null,
                Ask: null,
                Volume: volume,
                Currency: "USD",
                Sequence: null));
        }

        return results;
    }

    private static string? TryGetString(JsonElement obj, string key)
        => obj.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal? TryGetDecimal(JsonElement obj, string key)
    {
        if (!obj.TryGetProperty(key, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number)) return number;
        return value.ValueKind == JsonValueKind.String
            && decimal.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static long? TryGetLong(JsonElement obj, string key)
    {
        if (!obj.TryGetProperty(key, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)) return number;
        return value.ValueKind == JsonValueKind.String
            && long.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static DateTimeOffset? TryGetDateTimeOffset(JsonElement obj, string key)
    {
        if (!obj.TryGetProperty(key, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var raw = value.GetString();
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : null;
    }
}
