using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AccountingService.Application.Accounting;

public sealed class GatewayDistributedDataClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<GatewayDistributedDataClient> _logger;
    private readonly string? _gatewayBaseUrl;
    private readonly string? _serviceBearerToken;

    public GatewayDistributedDataClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        ILogger<GatewayDistributedDataClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _gatewayBaseUrl = configuration["DistributedData:GatewayBaseUrl"]?.Trim().TrimEnd('/');
        _serviceBearerToken = configuration["DistributedData:BearerToken"]?.Trim();
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_gatewayBaseUrl);
    public bool CanAuthenticateWithoutHttpContext => !string.IsNullOrWhiteSpace(_serviceBearerToken);

    public async Task<IReadOnlyList<RemoteFundSummary>> GetFundSummariesAsync(CancellationToken ct)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/api/admin/funds/summary", ct);
        await EnsureSuccessAsync(response, "/api/admin/funds/summary", ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonSerializer.DeserializeAsync<List<RemoteFundSummary>>(stream, JsonOptions, ct) ?? [];
    }

    public async Task<IReadOnlyList<RemoteTradingPosition>> GetTradingPositionsForFundAsync(string fundCode, CancellationToken ct)
    {
        using var client = CreateClient();
        using var portfoliosResponse = await client.GetAsync($"/api/admin/trading/portfolios?fundId={Uri.EscapeDataString(fundCode)}", ct);
        await EnsureSuccessAsync(portfoliosResponse, "/api/admin/trading/portfolios", ct);
        await using var portfoliosStream = await portfoliosResponse.Content.ReadAsStreamAsync(ct);
        var portfolios = await JsonSerializer.DeserializeAsync<List<RemoteTradingPortfolio>>(portfoliosStream, JsonOptions, ct) ?? [];

        var positions = new List<RemoteTradingPosition>();
        foreach (var portfolio in portfolios)
        {
            using var positionsResponse = await client.GetAsync($"/api/admin/trading/portfolios/{portfolio.PortfolioId}/positions", ct);
            await EnsureSuccessAsync(positionsResponse, "/api/admin/trading/portfolios/{portfolioId}/positions", ct);
            await using var positionsStream = await positionsResponse.Content.ReadAsStreamAsync(ct);
            var rows = await JsonSerializer.DeserializeAsync<List<RemoteTradingPosition>>(positionsStream, JsonOptions, ct) ?? [];
            positions.AddRange(rows);
        }

        return positions;
    }

    public async Task<IReadOnlyDictionary<string, decimal>> GetLatestQuotesAsync(IEnumerable<string> symbols, CancellationToken ct)
    {
        var normalized = symbols
            .Where(static s => !string.IsNullOrWhiteSpace(s))
            .Select(static s => s.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (normalized.Count == 0)
        {
            return new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        }

        using var client = CreateClient();
        var path = $"/api/market-data/v1/quotes?symbols={Uri.EscapeDataString(string.Join(",", normalized))}";
        using var response = await client.GetAsync(path, ct);
        await EnsureSuccessAsync(response, path, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var quotes = await JsonSerializer.DeserializeAsync<List<RemoteMarketQuote>>(stream, JsonOptions, ct) ?? [];
        return quotes.ToDictionary(q => q.Symbol.Trim().ToUpperInvariant(), q => q.LastPrice, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<long?> GetOutstandingSharesAsync(string fundCode, CancellationToken ct)
    {
        using var client = CreateClient();
        using var portfoliosResponse = await client.GetAsync($"/api/admin/trading/portfolios?fundId={Uri.EscapeDataString(fundCode)}", ct);
        await EnsureSuccessAsync(portfoliosResponse, "/api/admin/trading/portfolios", ct);
        await using var portfoliosStream = await portfoliosResponse.Content.ReadAsStreamAsync(ct);
        var portfolios = await JsonSerializer.DeserializeAsync<List<RemoteTradingPortfolio>>(portfoliosStream, JsonOptions, ct) ?? [];
        if (portfolios.Count == 0)
        {
            return null;
        }

        decimal totalUnits = 0m;
        foreach (var portfolio in portfolios)
        {
            using var balancesResponse = await client.GetAsync($"/api/admin/trading/portfolios/{portfolio.PortfolioId}/certificate-balances", ct);
            await EnsureSuccessAsync(balancesResponse, "/api/admin/trading/portfolios/{portfolioId}/certificate-balances", ct);
            await using var balancesStream = await balancesResponse.Content.ReadAsStreamAsync(ct);
            var balances = await JsonSerializer.DeserializeAsync<List<RemoteCertificateBalance>>(balancesStream, JsonOptions, ct) ?? [];
            totalUnits += balances.Sum(static balance => balance.Quantity);
        }

        return totalUnits > 0m ? decimal.ToInt64(totalUnits) : null;
    }

    private HttpClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_gatewayBaseUrl))
        {
            throw new InvalidOperationException("DistributedData:GatewayBaseUrl is not configured.");
        }

        var client = _httpClientFactory.CreateClient(nameof(GatewayDistributedDataClient));
        client.BaseAddress = new Uri(_gatewayBaseUrl, UriKind.Absolute);

        var bearer = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(bearer))
        {
            bearer = _serviceBearerToken;
        }

        if (!string.IsNullOrWhiteSpace(bearer))
        {
            client.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(bearer);
        }

        if (_gatewayBaseUrl.Contains("ngrok", StringComparison.OrdinalIgnoreCase))
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation("ngrok-skip-browser-warning", "true");
        }

        return client;
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, string path, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        _logger.LogWarning("Gateway request to {Path} failed with {StatusCode}. Body: {Body}", path, (int)response.StatusCode, body);
        response.EnsureSuccessStatusCode();
    }

    public sealed class RemoteFundSummary
    {
        public string FundId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Nav { get; set; }
        public decimal Aum { get; set; }
    }

    public sealed class RemoteTradingPortfolio
    {
        public Guid PortfolioId { get; set; }
        public string FundId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public sealed class RemoteTradingPosition
    {
        public Guid PortfolioId { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public string AssetClass { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal AvgCost { get; set; }
    }

    public sealed class RemoteMarketQuote
    {
        public string Symbol { get; set; } = string.Empty;
        public decimal LastPrice { get; set; }
    }

    public sealed class RemoteCertificateBalance
    {
        public decimal Quantity { get; set; }
    }
}
