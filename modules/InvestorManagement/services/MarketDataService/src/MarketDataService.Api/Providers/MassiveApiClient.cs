using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

internal interface IMassiveApiClient
{
    Task<MassiveApiResponse> GetSnapshotAsync(IReadOnlyList<string> symbols, CancellationToken ct);
    Task<MassiveApiResponse> GetLastTradeAsync(string symbol, CancellationToken ct);
    Task<MassiveApiResponse> GetLastQuoteAsync(string symbol, CancellationToken ct);
}

internal sealed class MassiveApiClient : IMassiveApiClient
{
    private static int _warnedMissingApiKey;

    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MassiveApiClient> _logger;
    private readonly MassiveProviderOptions _options;
    private readonly string? _fallbackApiKey;
    private readonly Uri _baseUri;

    public MassiveApiClient(
        HttpClient http,
        IConfiguration configuration,
        ILogger<MassiveApiClient> logger)
    {
        _http = http;
        _configuration = configuration;
        _logger = logger;

        var provider = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
        _options = provider.Massive ?? new MassiveProviderOptions();
        _fallbackApiKey = string.IsNullOrWhiteSpace(provider.ApiKey) ? null : provider.ApiKey.Trim();
        _baseUri = BuildBaseUri(_options.BaseUrl);
    }

    public Task<MassiveApiResponse> GetSnapshotAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var tickerAnyOf = string.Join(",", symbols);
        var query = $"type=stocks&ticker.any_of={Uri.EscapeDataString(tickerAnyOf)}&limit={Math.Clamp(symbols.Count, 1, 250)}";
        return SendAsync(HttpMethod.Get, _options.SnapshotPath, query, ct);
    }

    public Task<MassiveApiResponse> GetLastTradeAsync(string symbol, CancellationToken ct)
    {
        var path = _options.LastTradePathTemplate.Replace("{ticker}", Uri.EscapeDataString(symbol), StringComparison.OrdinalIgnoreCase);
        return SendAsync(HttpMethod.Get, path, null, ct);
    }

    public Task<MassiveApiResponse> GetLastQuoteAsync(string symbol, CancellationToken ct)
    {
        var path = _options.LastQuotePathTemplate.Replace("{ticker}", Uri.EscapeDataString(symbol), StringComparison.OrdinalIgnoreCase);
        return SendAsync(HttpMethod.Get, path, null, ct);
    }

    private async Task<MassiveApiResponse> SendAsync(HttpMethod method, string path, string? query, CancellationToken ct)
    {
        var timeoutSeconds = Math.Clamp(_options.RequestTimeoutSeconds, 1, 60);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        var requestUri = BuildRequestUri(path, query);
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (Interlocked.Exchange(ref _warnedMissingApiKey, 1) == 0)
            {
                _logger.LogWarning(
                    "Massive API key is not configured. Set MarketData:Provider:Massive:ApiKey or MarketData:Provider:ApiKey, " +
                    "environment variable MASSIVE_API_KEY, or User Secrets. Without a key, Massive returns 401 (API Key was not provided).");
            }
        }

        requestUri = ApplyApiKeyToUriIfNeeded(requestUri, apiKey);

        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        ApplyNonQueryCredentials(request.Headers, apiKey);

        try
        {
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                var bodyPreview = TruncateForLog(body, 500);
                _logger.LogWarning(
                    "Massive API call failed: {Method} {RequestUri} -> {StatusCode}. BodyPreview={BodyPreview}",
                    method.Method,
                    requestUri.GetLeftPart(UriPartial.Path),
                    (int)response.StatusCode,
                    bodyPreview);

                return MassiveApiResponse.Failure(response.StatusCode, body);
            }

            var doc = string.IsNullOrWhiteSpace(body)
                ? JsonDocument.Parse("{}")
                : JsonDocument.Parse(body);

            return MassiveApiResponse.Success(doc);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Massive API call timed out: {Method} {Path}", method.Method, requestUri.AbsolutePath);
            return MassiveApiResponse.Failure(HttpStatusCode.RequestTimeout, "request timeout");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Massive API call threw exception: {Method} {Path}", method.Method, requestUri.AbsolutePath);
            return MassiveApiResponse.Failure(null, ex.Message);
        }
    }

    private static Uri BuildBaseUri(string rawBaseUrl)
    {
        if (Uri.TryCreate(rawBaseUrl, UriKind.Absolute, out var uri))
        {
            return uri;
        }

        return new Uri("https://api.massive.com");
    }

    private Uri BuildRequestUri(string path, string? query)
    {
        var normalizedPath = path.StartsWith('/') ? path : "/" + path;
        var withQuery = string.IsNullOrWhiteSpace(query) ? normalizedPath : $"{normalizedPath}?{query}";
        return new Uri(_baseUri, withQuery);
    }

    private string? ResolveApiKey()
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey)) return _options.ApiKey.Trim();
        if (!string.IsNullOrWhiteSpace(_fallbackApiKey)) return _fallbackApiKey;

        // Prefer raw configuration in case Get<ProviderOptions>() nested binding misses Massive in some hosts.
        var fromConfig =
            _configuration["MarketData:Provider:Massive:ApiKey"]
            ?? _configuration["MarketData:Provider:ApiKey"];
        if (!string.IsNullOrWhiteSpace(fromConfig)) return fromConfig.Trim();

        var fromEnv = Environment.GetEnvironmentVariable("MASSIVE_API_KEY");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv.Trim();

        return null;
    }

    private string NormalizedApiKeyLocation()
    {
        var loc = (_options.ApiKeyLocation ?? string.Empty).Trim();
        return string.IsNullOrEmpty(loc) ? "Query" : loc;
    }

    private Uri ApplyApiKeyToUriIfNeeded(Uri uri, string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return uri;
        if (!string.Equals(NormalizedApiKeyLocation(), "Query", StringComparison.OrdinalIgnoreCase))
        {
            return uri;
        }

        var paramName = string.IsNullOrWhiteSpace(_options.ApiKeyQueryParam) ? "apiKey" : _options.ApiKeyQueryParam.Trim();
        return AppendQueryParameter(uri, paramName, apiKey);
    }

    private void ApplyNonQueryCredentials(HttpRequestHeaders headers, string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return;

        var loc = NormalizedApiKeyLocation();
        if (string.Equals(loc, "Query", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(loc, "Header", StringComparison.OrdinalIgnoreCase))
        {
            var headerName = string.IsNullOrWhiteSpace(_options.ApiKeyHeaderName) ? "X-API-Key" : _options.ApiKeyHeaderName.Trim();
            headers.TryAddWithoutValidation(headerName, apiKey);
            return;
        }

        if (string.Equals(loc, "Authorization", StringComparison.OrdinalIgnoreCase))
        {
            var scheme = string.IsNullOrWhiteSpace(_options.AuthScheme) ? "Bearer" : _options.AuthScheme.Trim();
            headers.Authorization = new AuthenticationHeaderValue(scheme, apiKey);
        }
    }

    private static Uri AppendQueryParameter(Uri uri, string name, string value)
    {
        var ub = new UriBuilder(uri);
        var existing = ub.Query.TrimStart('?');
        var segment = $"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}";
        ub.Query = string.IsNullOrEmpty(existing) ? segment : $"{existing}&{segment}";
        return ub.Uri;
    }

    private static string TruncateForLog(string? body, int maxLen)
    {
        if (string.IsNullOrEmpty(body)) return string.Empty;
        return body.Length <= maxLen ? body : body[..maxLen] + "...";
    }
}

internal sealed class MassiveApiResponse : IDisposable
{
    private MassiveApiResponse(bool isSuccess, JsonDocument? document, HttpStatusCode? statusCode, string? errorBody)
    {
        IsSuccess = isSuccess;
        Document = document;
        StatusCode = statusCode;
        ErrorBody = errorBody;
    }

    public bool IsSuccess { get; }
    public JsonDocument? Document { get; }
    public HttpStatusCode? StatusCode { get; }
    public string? ErrorBody { get; }

    public static MassiveApiResponse Success(JsonDocument document) => new(true, document, null, null);

    public static MassiveApiResponse Failure(HttpStatusCode? statusCode, string? errorBody) => new(false, null, statusCode, errorBody);

    public void Dispose()
    {
        Document?.Dispose();
    }
}
