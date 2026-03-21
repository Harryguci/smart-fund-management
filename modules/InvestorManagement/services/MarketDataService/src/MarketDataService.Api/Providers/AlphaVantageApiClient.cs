using System.Net;
using System.Text.Json;
using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

internal interface IAlphaVantageApiClient
{
    Task<AlphaVantageApiResponse> GetGlobalQuoteAsync(string symbol, CancellationToken ct);
    Task<AlphaVantageApiResponse> GetRealtimeBulkQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct);
}

internal sealed class AlphaVantageApiClient : IAlphaVantageApiClient
{
    private static int _warnedMissingApiKey;

    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AlphaVantageApiClient> _logger;
    private readonly AlphaVantageProviderOptions _options;
    private readonly string? _fallbackApiKey;
    private readonly Uri _baseUri;

    public AlphaVantageApiClient(
        HttpClient http,
        IConfiguration configuration,
        ILogger<AlphaVantageApiClient> logger)
    {
        _http = http;
        _configuration = configuration;
        _logger = logger;

        var provider = configuration.GetSection("MarketData:Provider").Get<ProviderOptions>() ?? new ProviderOptions();
        _options = provider.AlphaVantage ?? new AlphaVantageProviderOptions();
        _fallbackApiKey = string.IsNullOrWhiteSpace(provider.ApiKey) ? null : provider.ApiKey.Trim();
        _baseUri = BuildBaseUri(_options.BaseUrl);
    }

    public Task<AlphaVantageApiResponse> GetGlobalQuoteAsync(string symbol, CancellationToken ct)
    {
        var query = BuildCommonQuery("GLOBAL_QUOTE")
            + "&symbol=" + Uri.EscapeDataString(symbol);
        return SendAsync(query, ct);
    }

    public Task<AlphaVantageApiResponse> GetRealtimeBulkQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
    {
        var csv = string.Join(",", symbols);
        var query = BuildCommonQuery("REALTIME_BULK_QUOTES")
            + "&symbol=" + Uri.EscapeDataString(csv);
        return SendAsync(query, ct);
    }

    private async Task<AlphaVantageApiResponse> SendAsync(string query, CancellationToken ct)
    {
        var timeoutSeconds = Math.Clamp(_options.RequestTimeoutSeconds, 1, 60);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (Interlocked.Exchange(ref _warnedMissingApiKey, 1) == 0)
            {
                _logger.LogWarning(
                    "Alpha Vantage API key is not configured. Set MarketData:Provider:AlphaVantage:ApiKey or MarketData:Provider:ApiKey, " +
                    "environment variable ALPHA_VANTAGE_API_KEY, or User Secrets.");
            }
        }

        var requestUri = BuildRequestUri(query, apiKey);
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);

        try
        {
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Alpha Vantage API call failed: {RequestUri} -> {StatusCode}. BodyPreview={BodyPreview}",
                    requestUri.GetLeftPart(UriPartial.Path),
                    (int)response.StatusCode,
                    TruncateForLog(body, 500));
                return AlphaVantageApiResponse.Failure(response.StatusCode, body);
            }

            var doc = string.IsNullOrWhiteSpace(body)
                ? JsonDocument.Parse("{}")
                : JsonDocument.Parse(body);

            if (TryGetTopLevelError(doc.RootElement, out var apiError))
            {
                _logger.LogWarning(
                    "Alpha Vantage returned logical error: {RequestUri}. Message={Message}",
                    requestUri.GetLeftPart(UriPartial.Path),
                    TruncateForLog(apiError, 500));
                doc.Dispose();
                return AlphaVantageApiResponse.Failure(HttpStatusCode.TooManyRequests, apiError);
            }

            return AlphaVantageApiResponse.Success(doc);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Alpha Vantage API call timed out: {Path}", requestUri.AbsolutePath);
            return AlphaVantageApiResponse.Failure(HttpStatusCode.RequestTimeout, "request timeout");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Alpha Vantage API call threw exception: {Path}", requestUri.AbsolutePath);
            return AlphaVantageApiResponse.Failure(null, ex.Message);
        }
    }

    private string BuildCommonQuery(string function)
    {
        return $"function={Uri.EscapeDataString(function)}";
    }

    private Uri BuildRequestUri(string query, string? apiKey)
    {
        var ub = new UriBuilder(new Uri(_baseUri, _options.QueryPath));
        var composed = query;
        if (!string.IsNullOrWhiteSpace(_options.Entitlement))
        {
            composed += "&entitlement=" + Uri.EscapeDataString(_options.Entitlement.Trim());
        }

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            composed += "&apikey=" + Uri.EscapeDataString(apiKey);
        }

        ub.Query = composed;
        return ub.Uri;
    }

    private string? ResolveApiKey()
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey)) return _options.ApiKey.Trim();
        if (!string.IsNullOrWhiteSpace(_fallbackApiKey)) return _fallbackApiKey;

        var fromConfig =
            _configuration["MarketData:Provider:AlphaVantage:ApiKey"]
            ?? _configuration["MarketData:Provider:ApiKey"];
        if (!string.IsNullOrWhiteSpace(fromConfig)) return fromConfig.Trim();

        var fromEnv = Environment.GetEnvironmentVariable("ALPHA_VANTAGE_API_KEY");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv.Trim();

        return null;
    }

    private static bool TryGetTopLevelError(JsonElement root, out string message)
    {
        message = string.Empty;
        var keys = new[] { "Note", "Information", "Error Message" };
        foreach (var key in keys)
        {
            if (root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            {
                message = value.GetString() ?? string.Empty;
                return !string.IsNullOrWhiteSpace(message);
            }
        }

        return false;
    }

    private static Uri BuildBaseUri(string rawBaseUrl)
    {
        if (Uri.TryCreate(rawBaseUrl, UriKind.Absolute, out var absolute))
        {
            return absolute;
        }

        return new Uri("https://www.alphavantage.co", UriKind.Absolute);
    }

    private static string TruncateForLog(string? body, int maxLen)
    {
        if (string.IsNullOrEmpty(body)) return string.Empty;
        return body.Length <= maxLen ? body : body[..maxLen] + "...";
    }
}

internal sealed class AlphaVantageApiResponse : IDisposable
{
    private AlphaVantageApiResponse(bool isSuccess, JsonDocument? document, HttpStatusCode? statusCode, string? errorBody)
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

    public static AlphaVantageApiResponse Success(JsonDocument document)
        => new(true, document, HttpStatusCode.OK, null);

    public static AlphaVantageApiResponse Failure(HttpStatusCode? statusCode, string? body)
        => new(false, null, statusCode, body);

    public void Dispose()
    {
        Document?.Dispose();
    }
}
