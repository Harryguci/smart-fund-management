using System.Net.Http.Headers;
using System.Text.Json;

namespace FundBalanceService.Api.Infrastructure;

internal sealed record MarketQuoteDto(
    string Symbol,
    string Currency,
    decimal LastPrice,
    decimal? Bid,
    decimal? Ask,
    long? Volume,
    DateTimeOffset TsUtc,
    DateTimeOffset? ProviderTsUtc,
    string Provider,
    long? Sequence
);

internal interface IMarketDataClient
{
    Task<IReadOnlyList<MarketQuoteDto>> GetLatestQuotesAsync(
        IReadOnlyList<string> symbols,
        string? bearerToken,
        CancellationToken ct);
}

internal sealed class MarketDataClient : IMarketDataClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public MarketDataClient(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _baseUrl = (configuration["MarketDataService:BaseUrl"] ?? "http://localhost:5200").TrimEnd('/');
    }

    public async Task<IReadOnlyList<MarketQuoteDto>> GetLatestQuotesAsync(
        IReadOnlyList<string> symbols,
        string? bearerToken,
        CancellationToken ct)
    {
        var cleaned = symbols
            .Select(s => (s ?? string.Empty).Trim().ToUpperInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(200)
            .ToList();

        if (cleaned.Count == 0) return Array.Empty<MarketQuoteDto>();

        var qs = Uri.EscapeDataString(string.Join(",", cleaned));
        var uri = new Uri($"{_baseUrl}/api/v1/quotes?symbols={qs}");

        using var req = new HttpRequestMessage(HttpMethod.Get, uri);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        var quotes = await JsonSerializer.DeserializeAsync<List<MarketQuoteDto>>(stream, JsonOptions, ct);
        return quotes ?? new List<MarketQuoteDto>();
    }
}

