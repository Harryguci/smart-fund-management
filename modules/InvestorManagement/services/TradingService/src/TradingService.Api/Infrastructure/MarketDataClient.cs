using System.Net.Http.Headers;
using System.Text.Json;
using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure;

internal interface IMarketDataClient
{
    Task<IReadOnlyList<MarketQuoteDto>> GetLatestQuotesAsync(IReadOnlyList<string> symbols, string? bearerToken, CancellationToken ct);
}

internal sealed class MarketDataClient : IMarketDataClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public MarketDataClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<IReadOnlyList<MarketQuoteDto>> GetLatestQuotesAsync(IReadOnlyList<string> symbols, string? bearerToken, CancellationToken ct)
    {
        if (symbols.Count == 0) return Array.Empty<MarketQuoteDto>();

        var baseUrl = _config["MarketDataService:BaseUrl"]?.TrimEnd('/') ?? "http://localhost:5200";
        var url = $"{baseUrl}/api/v1/quotes?symbols={Uri.EscapeDataString(string.Join(",", symbols))}";

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        using var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        var raw = await res.Content.ReadAsStringAsync(ct);
        var quotes = JsonSerializer.Deserialize<List<MarketQuoteDto>>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return quotes ?? new List<MarketQuoteDto>();
    }
}

