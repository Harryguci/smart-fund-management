using System.Net.Http.Headers;
using System.Text;
using MarketDataService.Api.Infrastructure;
using Microsoft.Extensions.Options;

namespace MarketDataService.Api.Providers;

/// <summary>
/// EODData Data Web Service client (SOAP 1.1). Documented operations: Login, SymbolHistoryPeriodByDateRange.
/// See https://ws.eoddata.com/data.asmx
/// </summary>
internal sealed class EodDataSoapClient
{
    private readonly HttpClient _http;
    private readonly IOptionsMonitor<EodDataOptions> _options;
    private readonly ILogger<EodDataSoapClient> _logger;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private readonly SemaphoreSlim _delayLock = new(1, 1);
    private string? _cachedToken;
    private DateTimeOffset _tokenCachedAt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;

    public EodDataSoapClient(
        HttpClient http,
        IOptionsMonitor<EodDataOptions> options,
        ILogger<EodDataSoapClient> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;
    }

    public async Task<IReadOnlyList<EodBarRow>> FetchDailyBarsAsync(
        string exchange,
        string symbol,
        DateTime startDate,
        DateTime endDate,
        CancellationToken ct)
    {
        var o = _options.CurrentValue;
        var url = o.WebServiceUrl.Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException("EodData:WebServiceUrl is not configured.");
        }

        await ThrottleAsync(o, ct);

        var token = await GetTokenAsync(ct);
        var period = string.IsNullOrWhiteSpace(o.Period) ? "d" : o.Period.Trim();

        var body = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <SymbolHistoryPeriodByDateRange xmlns="https://ws.eoddata.com/Data">
                  <Token>{XmlEncode(token)}</Token>
                  <Exchange>{XmlEncode(exchange)}</Exchange>
                  <Symbol>{XmlEncode(symbol)}</Symbol>
                  <StartDate>{startDate:yyyyMMdd}</StartDate>
                  <EndDate>{endDate:yyyyMMdd}</EndDate>
                  <Period>{XmlEncode(period)}</Period>
                </SymbolHistoryPeriodByDateRange>
              </soap:Body>
            </soap:Envelope>
            """;

        using var content = new StringContent(body, Encoding.UTF8, "text/xml");
        content.Headers.ContentType = new MediaTypeHeaderValue("text/xml") { CharSet = "utf-8" };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = content;
        request.Headers.TryAddWithoutValidation("SOAPAction", "\"https://ws.eoddata.com/Data/SymbolHistoryPeriodByDateRange\"");

        var response = await _http.SendAsync(request, ct);
        var xml = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("EODData SymbolHistory HTTP {Status}: {Snippet}", (int)response.StatusCode, Truncate(xml, 500));
            throw new HttpRequestException($"EODData SymbolHistory failed: HTTP {(int)response.StatusCode}");
        }

        if (EodDataSoapParsing.HasSoapFault(xml))
        {
            _logger.LogWarning("EODData SOAP Fault: {Snippet}", Truncate(xml, 800));
            throw new InvalidOperationException("EODData returned a SOAP fault.");
        }

        var msg = EodDataSoapParsing.ParseResultMessage(xml);
        if (!string.IsNullOrWhiteSpace(msg)
            && !msg.Contains("success", StringComparison.OrdinalIgnoreCase)
            && !msg.Contains("ok", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("EODData result message: {Message}", msg);
        }

        return EodDataSoapParsing.ParseQuotes(xml, "eoddata", exchange, symbol, currency: null);
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        var o = _options.CurrentValue;
        if (string.IsNullOrWhiteSpace(o.Username) || string.IsNullOrWhiteSpace(o.Password))
        {
            throw new InvalidOperationException("EodData:Username and EodData:Password are required for SOAP login.");
        }

        await _tokenLock.WaitAsync(ct);
        try
        {
            if (!string.IsNullOrEmpty(_cachedToken)
                && DateTimeOffset.UtcNow - _tokenCachedAt < TimeSpan.FromMinutes(25))
            {
                return _cachedToken;
            }

            await ThrottleAsync(o, ct);

            var url = o.WebServiceUrl.Trim();
            var body = $"""
                <?xml version="1.0" encoding="utf-8"?>
                <soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
                  <soap:Body>
                    <Login xmlns="https://ws.eoddata.com/Data">
                      <username>{XmlEncode(o.Username)}</username>
                      <password>{XmlEncode(o.Password)}</password>
                    </Login>
                  </soap:Body>
                </soap:Envelope>
                """;

            using var content = new StringContent(body, Encoding.UTF8, "text/xml");
            content.Headers.ContentType = new MediaTypeHeaderValue("text/xml") { CharSet = "utf-8" };

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = content;
            request.Headers.TryAddWithoutValidation("SOAPAction", "\"https://ws.eoddata.com/Data/Login\"");

            var response = await _http.SendAsync(request, ct);
            var xml = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("EODData Login HTTP {Status}: {Snippet}", (int)response.StatusCode, Truncate(xml, 500));
                throw new HttpRequestException($"EODData Login failed: HTTP {(int)response.StatusCode}");
            }

            var token = EodDataSoapParsing.ParseLoginToken(xml);
            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogWarning("EODData Login returned no token: {Snippet}", Truncate(xml, 600));
                throw new InvalidOperationException("EODData login did not return a token.");
            }

            _cachedToken = token;
            _tokenCachedAt = DateTimeOffset.UtcNow;
            return token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private async Task ThrottleAsync(EodDataOptions o, CancellationToken ct)
    {
        var delayMs = Math.Clamp(o.MinDelayBetweenRequestsMs, 0, 60_000);
        if (delayMs <= 0) return;

        await _delayLock.WaitAsync(ct);
        try
        {
            var elapsed = DateTimeOffset.UtcNow - _lastRequestAt;
            var wait = TimeSpan.FromMilliseconds(delayMs) - elapsed;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, ct);
            }

            _lastRequestAt = DateTimeOffset.UtcNow;
        }
        finally
        {
            _delayLock.Release();
        }
    }

    private static string XmlEncode(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max] + "...";
}
