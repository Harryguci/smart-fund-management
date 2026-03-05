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

        var uri = BuildQuotesUri(normalizedSymbols);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            request.Headers.TryAddWithoutValidation(_apiKeyHeaderName, _apiKey);
        }

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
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

            if (!TryGetString(item, _symbolField, out var symbol)) continue;
            if (!TryGetDecimal(item, _priceField, out var price)) continue;

            DateTimeOffset? providerTsUtc = null;
            if (TryGetString(item, _timestampField, out var tsString))
            {
                providerTsUtc = TryParseTimestamp(tsString);
            }

            results.Add(new ProviderQuote(
                Symbol: symbol.ToUpperInvariant(),
                LastPrice: price,
                ProviderTsUtc: providerTsUtc));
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

