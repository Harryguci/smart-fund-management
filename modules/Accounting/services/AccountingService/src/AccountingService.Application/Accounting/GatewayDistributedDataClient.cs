using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    private readonly string? _authorityBaseUrl;
    private readonly string? _clientId;
    private readonly string? _clientSecret;
    private readonly string? _scope;
    private readonly SemaphoreSlim _tokenRefreshLock = new(1, 1);

    private string? _cachedServiceAuthorizationHeader;
    private DateTimeOffset _cachedServiceAuthorizationExpiresAtUtc;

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
        _authorityBaseUrl = configuration["DistributedData:Authority"]?.Trim().TrimEnd('/');
        _clientId = configuration["DistributedData:ClientId"]?.Trim();
        _clientSecret = configuration["DistributedData:ClientSecret"]?.Trim();
        _scope = configuration["DistributedData:Scope"]?.Trim();
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_gatewayBaseUrl);

    public bool CanAuthenticateWithoutHttpContext =>
        !string.IsNullOrWhiteSpace(_serviceBearerToken) || CanUseClientCredentials;

    private bool CanUseClientCredentials =>
        !string.IsNullOrWhiteSpace(_authorityBaseUrl) &&
        !string.IsNullOrWhiteSpace(_clientId) &&
        !string.IsNullOrWhiteSpace(_clientSecret);

    public async Task<IReadOnlyList<RemoteFundSummary>> GetFundSummariesAsync(CancellationToken ct)
    {
        using var client = await CreateClientAsync(ct);
        using var response = await client.GetAsync("/api/admin/funds/summary", ct);
        await EnsureSuccessAsync(response, "/api/admin/funds/summary", ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonSerializer.DeserializeAsync<List<RemoteFundSummary>>(stream, JsonOptions, ct) ?? [];
    }

    public async Task<IReadOnlyList<RemoteTradingPosition>> GetTradingPositionsForFundAsync(string fundCode, CancellationToken ct)
    {
        using var client = await CreateClientAsync(ct);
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

        using var client = await CreateClientAsync(ct);
        var path = $"/api/market-data/v1/quotes?symbols={Uri.EscapeDataString(string.Join(",", normalized))}";
        using var response = await client.GetAsync(path, ct);
        await EnsureSuccessAsync(response, path, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var quotes = await JsonSerializer.DeserializeAsync<List<RemoteMarketQuote>>(stream, JsonOptions, ct) ?? [];
        return quotes.ToDictionary(q => q.Symbol.Trim().ToUpperInvariant(), q => q.LastPrice, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Total fund units outstanding from the investor certificate ledger (FundBalanceService),
    /// via gateway: same source as admin ledger reconciliation.
    /// </summary>
    public async Task<long?> GetOutstandingSharesAsync(string fundCode, CancellationToken ct)
    {
        using var client = await CreateClientAsync(ct);
        var path = $"/api/admin/funds/certificates/ledger-reconciliation?fundId={Uri.EscapeDataString(fundCode)}";
        using var response = await client.GetAsync(path, ct);
        await EnsureSuccessAsync(response, path, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var rows = await JsonSerializer.DeserializeAsync<List<RemoteCertificateLedgerReconciliationRow>>(stream, JsonOptions, ct) ?? [];
        var row = rows.FirstOrDefault(r => string.Equals(r.FundId, fundCode, StringComparison.OrdinalIgnoreCase))
            ?? rows.FirstOrDefault();
        if (row is null || row.PositionsSumUnits <= 0m)
        {
            _logger.LogWarning(
                "No certificate ledger position total for fund {FundCode} from gateway {Path}.",
                fundCode,
                path);
            return null;
        }

        var totalUnits = decimal.ToInt64(decimal.Round(row.PositionsSumUnits, 0, MidpointRounding.AwayFromZero));
        _logger.LogInformation(
            "Outstanding shares for fund {FundCode} from certificate ledger: {Shares} (positions sum; movements net {MovementsNet}).",
            fundCode,
            totalUnits,
            row.MovementsNetUnits);
        return totalUnits;
    }

    private async Task<HttpClient> CreateClientAsync(CancellationToken ct)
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
            bearer = await GetServiceAuthorizationHeaderAsync(ct);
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

    private async Task<string?> GetServiceAuthorizationHeaderAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_serviceBearerToken))
        {
            return NormalizeBearer(_serviceBearerToken);
        }

        if (!CanUseClientCredentials)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_cachedServiceAuthorizationHeader) &&
            _cachedServiceAuthorizationExpiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(1))
        {
            return _cachedServiceAuthorizationHeader;
        }

        await _tokenRefreshLock.WaitAsync(ct);
        try
        {
            if (!string.IsNullOrWhiteSpace(_cachedServiceAuthorizationHeader) &&
                _cachedServiceAuthorizationExpiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                return _cachedServiceAuthorizationHeader;
            }

            var authority = _authorityBaseUrl!;
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{authority}/connect/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = _clientId!,
                    ["client_secret"] = _clientSecret!,
                    ["scope"] = string.IsNullOrWhiteSpace(_scope) ? "SmartFundManagementSystemApplication" : _scope!,
                })
            };

            if (authority.Contains("ngrok", StringComparison.OrdinalIgnoreCase))
            {
                request.Headers.TryAddWithoutValidation("ngrok-skip-browser-warning", "true");
            }

            var tokenClient = _httpClientFactory.CreateClient($"{nameof(GatewayDistributedDataClient)}.Token");
            using var response = await tokenClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Failed to acquire distributed data token from {Authority}. Status={StatusCode}, Body={Body}",
                    authority,
                    (int)response.StatusCode,
                    body);
                response.EnsureSuccessStatusCode();
            }

            var tokenPayload = JsonSerializer.Deserialize<TokenResponse>(body, JsonOptions);
            if (tokenPayload is null || string.IsNullOrWhiteSpace(tokenPayload.AccessToken))
            {
                throw new InvalidOperationException("Distributed token endpoint returned no access_token.");
            }

            _cachedServiceAuthorizationHeader = $"Bearer {tokenPayload.AccessToken}";
            _cachedServiceAuthorizationExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, tokenPayload.ExpiresIn));
            return _cachedServiceAuthorizationHeader;
        }
        finally
        {
            _tokenRefreshLock.Release();
        }
    }

    private static string NormalizeBearer(string token) =>
        token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? token : $"Bearer {token}";

    public async Task PostJsonAsync(string relativePath, object payload, CancellationToken ct)
    {
        using var client = await CreateClientAsync(ct);
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(relativePath, content, ct);
        await EnsureSuccessAsync(response, relativePath, ct);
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

    public sealed class RemoteCertificateLedgerReconciliationRow
    {
        public string FundId { get; set; } = string.Empty;
        public decimal PositionsSumUnits { get; set; }
        public decimal MovementsNetUnits { get; set; }
        public bool IsConsistent { get; set; }
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
