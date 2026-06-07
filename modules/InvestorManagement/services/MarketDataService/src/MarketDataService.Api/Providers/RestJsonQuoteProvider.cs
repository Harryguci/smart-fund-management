using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MarketDataService.Api.Providers;

internal sealed class RestJsonQuoteProvider : IStockQuoteProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly ILogger<RestJsonQuoteProvider> _logger;

    private readonly string _baseUrl;
    private readonly string _quotesPath;
    private readonly string? _apiKey;
    private readonly string _apiKeyHeaderName;

    private readonly string _symbolField;
    private readonly string _priceField;
    private readonly string _timestampField;

    public RestJsonQuoteProvider(HttpClient http, IConfiguration configuration, ILogger<RestJsonQuoteProvider> logger)
    {
        _http = http;
        _logger = logger;

        var provider = configuration.GetSection("MarketData:Provider");
        _baseUrl = (provider["BaseUrl"] ?? string.Empty).TrimEnd('/');
        _quotesPath = provider["QuotesPath"] ?? "/quotes";
        _apiKey = string.IsNullOrWhiteSpace(provider["ApiKey"]) ? null : provider["ApiKey"];
        _apiKeyHeaderName = provider["ApiKeyHeaderName"] ?? "X-API-Key";

        _symbolField = provider["SymbolField"] ?? "symbol";
        _priceField = provider["PriceField"] ?? "price";
        _timestampField = provider["TimestampField"] ?? "timestamp";
    }

    public string ProviderName => "rest-json";

    public async Task<IReadOnlyList<ProviderQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_baseUrl))
        {
            _logger.LogWarning("MarketData.Provider.BaseUrl is not set; returning empty quote set.");
            return Array.Empty<ProviderQuote>();
        }

        var normalizedSymbols = symbols
            .Select(s => (s ?? string.Empty).Trim().ToUpperInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedSymbols.Count == 0) return Array.Empty<ProviderQuote>();

        var batchResults = await TryFetchQuotesAsync(normalizedSymbols, ct);
        if (batchResults.Count == normalizedSymbols.Count)
        {
            return batchResults;
        }

        var resultsBySymbol = new Dictionary<string, ProviderQuote>(StringComparer.OrdinalIgnoreCase);
        foreach (var quote in batchResults)
        {
            resultsBySymbol[quote.Symbol] = quote;
        }

        var missingSymbols = normalizedSymbols
            .Where(symbol => !resultsBySymbol.ContainsKey(symbol))
            .ToList();

        if (missingSymbols.Count == 0)
        {
            return resultsBySymbol.Values.ToList();
        }

        _logger.LogWarning(
            "Batch quote fetch returned {Returned}/{Requested} symbols; retrying missing symbols individually.",
            batchResults.Count,
            normalizedSymbols.Count);

        foreach (var symbol in missingSymbols)
        {
            try
            {
                var singleQuote = await TryFetchSingleQuoteAsync(symbol, ct);
                if (singleQuote is not null)
                {
                    resultsBySymbol[symbol] = singleQuote;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Single-symbol quote fetch failed for {Symbol}", symbol);
            }
        }

        if (resultsBySymbol.Count > 0)
        {
            return resultsBySymbol.Values.ToList();
        }

        _logger.LogWarning("No quotes returned from batch or per-symbol fallback for requested symbols: {Symbols}", string.Join(", ", normalizedSymbols));
        return Array.Empty<ProviderQuote>();
    }

    private async Task<IReadOnlyList<ProviderQuote>> TryFetchQuotesAsync(
        IReadOnlyList<string> symbols,
        CancellationToken ct)
    {
        try
        {
            var uri = BuildQuotesUri(symbols);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (!string.IsNullOrWhiteSpace(_apiKey))
            {
                request.Headers.TryAddWithoutValidation(_apiKeyHeaderName, _apiKey);
            }

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Batch quote request failed with status {StatusCode} for {Count} symbols.",
                    (int)response.StatusCode,
                    symbols.Count);
                return Array.Empty<ProviderQuote>();
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await ParseQuoteResponseAsync(stream, _symbolField, _priceField, _timestampField, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Batch quote request failed for {Count} symbols.", symbols.Count);
            return Array.Empty<ProviderQuote>();
        }
    }

    private async Task<ProviderQuote?> TryFetchSingleQuoteAsync(string symbol, CancellationToken ct)
    {
        var quotes = await TryFetchQuotesAsync([symbol], ct);
        return quotes.FirstOrDefault(q => q.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<List<ProviderQuote>> ParseQuoteResponseAsync(
        Stream stream,
        string symbolField,
        string priceField,
        string timestampField,
        CancellationToken ct)
    {
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var root = doc.RootElement;
        var items = root.ValueKind switch
        {
            JsonValueKind.Array => root.EnumerateArray().ToList(),
            JsonValueKind.Object => TryGetArrayFromObject(root),
            _ => new List<JsonElement>()
        };

        var results = new List<ProviderQuote>(items.Count);
        foreach (var item in items)
        {
            if (item.ValueKind != JsonValueKind.Object) continue;

            if (!TryGetString(item, symbolField, out var symbol)) continue;
            if (!TryGetDecimal(item, priceField, out var price)) continue;
            var currency = TryGetString(item, "currency", out var rawCurrency)
                ? rawCurrency.Trim().ToUpperInvariant()
                : "VND";

            DateTimeOffset? providerTsUtc = null;
            if (TryGetString(item, timestampField, out var tsString))
            {
                providerTsUtc = TryParseTimestamp(tsString);
            }

            results.Add(new ProviderQuote(
                Symbol: symbol.ToUpperInvariant(),
                LastPrice: price,
                ProviderTsUtc: providerTsUtc,
                Currency: string.IsNullOrWhiteSpace(currency) ? "VND" : currency));
        }

        return results;
    }

    private Uri BuildQuotesUri(IReadOnlyList<string> symbols)
    {
        var query = string.Join(",", symbols);
        var path = _quotesPath.StartsWith('/') ? _quotesPath : "/" + _quotesPath;
        return new Uri($"{_baseUrl}{path}?symbols={Uri.EscapeDataString(query)}");
    }

    private static List<JsonElement> TryGetArrayFromObject(JsonElement obj)
    {
        // Common conventions: { data: [...] } or { quotes: [...] }
        foreach (var key in new[] { "data", "quotes", "result", "results" })
        {
            if (obj.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.Array)
            {
                return prop.EnumerateArray().ToList();
            }
        }
        return new List<JsonElement>();
    }

    private static bool TryGetString(JsonElement obj, string field, out string value)
    {
        value = string.Empty;
        if (!obj.TryGetProperty(field, out var prop)) return false;
        if (prop.ValueKind == JsonValueKind.String)
        {
            value = prop.GetString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }
        return false;
    }

    private static bool TryGetDecimal(JsonElement obj, string field, out decimal value)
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

    private static DateTimeOffset? TryParseTimestamp(string ts)
    {
        if (DateTimeOffset.TryParse(ts, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto))
        {
            return dto.ToUniversalTime();
        }
        return null;
    }
}

