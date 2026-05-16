namespace MarketDataService.Api.Infrastructure;

internal static class MarketSymbolRouting
{
    private static readonly HashSet<string> GlobalSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        "SPY",
        "QQQ",
        "IEF",
        "DJI",
        "IXIC",
        "N225",
        "GOLD",
        "GLD",
        "XAUUSD",
        "SPX",
        "NDX",
    };

    private static readonly HashSet<string> VietnamSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        "VNINDEX",
        "VN30",
        "VN30F1M",
        "HNXINDEX",
        "HNX-INDEX",
    };

    internal static string ResolvePrimaryProvider(string symbol, string? configuredProvider = null)
    {
        if (!string.IsNullOrWhiteSpace(configuredProvider))
        {
            return configuredProvider.Trim();
        }

        return IsGlobalSymbol(symbol) ? "alphavantage" : "rest-json";
    }

    internal static IReadOnlyList<string> ResolveProviderCandidates(string symbol, string? configuredProvider = null)
    {
        var ordered = new List<string>(4);

        void Add(string? provider)
        {
            var normalized = (provider ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(normalized)) return;
            if (ordered.Any(p => string.Equals(p, normalized, StringComparison.OrdinalIgnoreCase))) return;
            ordered.Add(normalized);
        }

        Add(configuredProvider);

        if (IsGlobalSymbol(symbol))
        {
            Add("alphavantage");
            Add("massive");
            Add("rest-json");
        }
        else if (IsVietnamSymbol(symbol))
        {
            Add("rest-json");
            Add("massive");
            Add("alphavantage");
        }
        else
        {
            Add("rest-json");
            Add("alphavantage");
            Add("massive");
        }

        return ordered;
    }

    internal static bool IsGlobalSymbol(string symbol)
    {
        var normalized = Normalize(symbol);
        return !string.IsNullOrWhiteSpace(normalized) && GlobalSymbols.Contains(normalized);
    }

    internal static bool IsVietnamSymbol(string symbol)
    {
        var normalized = Normalize(symbol);
        return !string.IsNullOrWhiteSpace(normalized) && VietnamSymbols.Contains(normalized);
    }

    private static string Normalize(string? symbol)
    {
        return (symbol ?? string.Empty).Trim().ToUpperInvariant();
    }
}
