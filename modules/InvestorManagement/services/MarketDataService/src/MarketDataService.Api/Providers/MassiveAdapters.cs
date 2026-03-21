using System.Globalization;
using System.Text.Json;

namespace MarketDataService.Api.Providers;

internal interface IMassiveSnapshotAdapter
{
    MassiveSnapshotAdaptResult Adapt(JsonElement root);
}

internal interface IMassiveLastTradeAdapter
{
    MassiveLastTradeData? Adapt(JsonElement root, string symbol);
}

internal interface IMassiveLastQuoteAdapter
{
    MassiveLastQuoteData? Adapt(JsonElement root, string symbol);
}

internal sealed class MassiveSnapshotAdapter : IMassiveSnapshotAdapter
{
    public MassiveSnapshotAdaptResult Adapt(JsonElement root)
    {
        var quotes = new List<ProviderQuote>();
        var failedSymbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!TryGetResultsArray(root, out var results))
        {
            return new MassiveSnapshotAdaptResult(quotes, failedSymbols);
        }

        foreach (var row in results.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object) continue;
            if (!MassiveJsonHelpers.TryGetString(row, "ticker", out var symbol)) continue;
            symbol = symbol.ToUpperInvariant();

            if (row.TryGetProperty("error", out var errorProp) &&
                errorProp.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(errorProp.GetString()))
            {
                failedSymbols.Add(symbol);
                continue;
            }

            decimal? lastPrice = null;
            decimal? bid = null;
            decimal? ask = null;
            long? volume = null;
            long? sequence = null;
            DateTimeOffset? providerTsUtc = null;

            if (row.TryGetProperty("last_trade", out var lastTrade) && lastTrade.ValueKind == JsonValueKind.Object)
            {
                if (MassiveJsonHelpers.TryGetDecimal(lastTrade, "price", out var p)) lastPrice = p;
                if (MassiveJsonHelpers.TryGetInt64(lastTrade, "q", out var q)) sequence = q;
                if (MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(lastTrade, "last_updated", out var ts) ||
                    MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(lastTrade, "t", out ts))
                {
                    providerTsUtc = ts;
                }
            }

            if (row.TryGetProperty("last_quote", out var lastQuote) && lastQuote.ValueKind == JsonValueKind.Object)
            {
                if (MassiveJsonHelpers.TryGetDecimal(lastQuote, "bid", out var b)) bid = b;
                if (MassiveJsonHelpers.TryGetDecimal(lastQuote, "ask", out var a)) ask = a;
                if (providerTsUtc is null &&
                    (MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(lastQuote, "last_updated", out var qts) ||
                     MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(lastQuote, "t", out qts)))
                {
                    providerTsUtc = qts;
                }
            }

            if (row.TryGetProperty("session", out var session) && session.ValueKind == JsonValueKind.Object)
            {
                if (MassiveJsonHelpers.TryGetInt64(session, "volume", out var v)) volume = v;
                if (lastPrice is null && MassiveJsonHelpers.TryGetDecimal(session, "close", out var close)) lastPrice = close;
            }

            if (lastPrice is null)
            {
                failedSymbols.Add(symbol);
                continue;
            }

            quotes.Add(new ProviderQuote(
                Symbol: symbol,
                LastPrice: lastPrice.Value,
                ProviderTsUtc: providerTsUtc,
                Bid: bid,
                Ask: ask,
                Volume: volume,
                Currency: "USD",
                Sequence: sequence));
        }

        return new MassiveSnapshotAdaptResult(quotes, failedSymbols);
    }

    private static bool TryGetResultsArray(JsonElement root, out JsonElement results)
    {
        results = default;
        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("results", out results)
            && results.ValueKind == JsonValueKind.Array;
    }
}

internal sealed class MassiveLastTradeAdapter : IMassiveLastTradeAdapter
{
    public MassiveLastTradeData? Adapt(JsonElement root, string symbol)
    {
        if (!MassiveJsonHelpers.TryGetResultsObject(root, out var results)) return null;

        if (!MassiveJsonHelpers.TryGetDecimal(results, "p", out var price)) return null;

        DateTimeOffset? ts = null;
        if (MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(results, "t", out var parsedTs) ||
            MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(results, "y", out parsedTs))
        {
            ts = parsedTs;
        }

        long? sequence = null;
        if (MassiveJsonHelpers.TryGetInt64(results, "q", out var q)) sequence = q;

        return new MassiveLastTradeData(symbol.ToUpperInvariant(), price, ts, sequence);
    }
}

internal sealed class MassiveLastQuoteAdapter : IMassiveLastQuoteAdapter
{
    public MassiveLastQuoteData? Adapt(JsonElement root, string symbol)
    {
        if (!MassiveJsonHelpers.TryGetResultsObject(root, out var results)) return null;

        decimal? bid = null;
        decimal? ask = null;

        if (MassiveJsonHelpers.TryGetDecimal(results, "p", out var b)) bid = b;
        if (MassiveJsonHelpers.TryGetDecimal(results, "P", out var a)) ask = a;

        if (bid is null && ask is null) return null;

        DateTimeOffset? ts = null;
        if (MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(results, "t", out var parsedTs) ||
            MassiveJsonHelpers.TryGetDateTimeOffsetFromUnixNanos(results, "y", out parsedTs))
        {
            ts = parsedTs;
        }

        return new MassiveLastQuoteData(symbol.ToUpperInvariant(), bid, ask, ts);
    }
}

internal sealed record MassiveSnapshotAdaptResult(
    IReadOnlyList<ProviderQuote> Quotes,
    IReadOnlySet<string> FailedSymbols);

internal sealed record MassiveLastTradeData(
    string Symbol,
    decimal LastPrice,
    DateTimeOffset? ProviderTsUtc,
    long? Sequence);

internal sealed record MassiveLastQuoteData(
    string Symbol,
    decimal? Bid,
    decimal? Ask,
    DateTimeOffset? ProviderTsUtc);

internal static class MassiveJsonHelpers
{
    public static bool TryGetResultsObject(JsonElement root, out JsonElement results)
    {
        results = default;
        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("results", out results)
            && results.ValueKind == JsonValueKind.Object;
    }

    public static bool TryGetString(JsonElement obj, string field, out string value)
    {
        value = string.Empty;
        if (!obj.TryGetProperty(field, out var prop) || prop.ValueKind != JsonValueKind.String) return false;
        value = prop.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    public static bool TryGetDecimal(JsonElement obj, string field, out decimal value)
    {
        value = default;
        if (!obj.TryGetProperty(field, out var prop)) return false;
        return prop.ValueKind switch
        {
            JsonValueKind.Number => prop.TryGetDecimal(out value),
            JsonValueKind.String => decimal.TryParse(prop.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value),
            _ => false
        };
    }

    public static bool TryGetInt64(JsonElement obj, string field, out long value)
    {
        value = default;
        if (!obj.TryGetProperty(field, out var prop)) return false;
        return prop.ValueKind switch
        {
            JsonValueKind.Number => prop.TryGetInt64(out value),
            JsonValueKind.String => long.TryParse(prop.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value),
            _ => false
        };
    }

    public static bool TryGetDateTimeOffsetFromUnixNanos(JsonElement obj, string field, out DateTimeOffset value)
    {
        value = default;
        if (!TryGetInt64(obj, field, out var nanos) || nanos <= 0) return false;

        // Massive returns timestamps as Unix nanoseconds.
        var ticks = nanos / 100;
        value = new DateTimeOffset(ticks + DateTimeOffset.UnixEpoch.Ticks, TimeSpan.Zero);
        return true;
    }
}
