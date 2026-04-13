namespace MarketDataService.Api.Infrastructure;

/// <summary>
/// EODData integration: uses the documented SOAP web service at ws.eoddata.com (SymbolHistoryPeriodByDateRange, Period "d").
/// REST apiKey flows described on https://eoddata.com/products/api.aspx are separate; configure WebServiceUrl if EODData adds REST OHLCV for your account.
/// </summary>
/// <remarks>
/// Bind from configuration section <c>EodData</c> in appsettings or environment variables with the <c>EodData__*</c> prefix
/// (for example <c>EodData__Username</c>, <c>EodData__Password</c>, <c>EodData__Enabled</c>, <c>EodData__DefaultExchange</c>).
/// </remarks>
internal sealed class EodDataOptions
{
    public bool Enabled { get; init; }

    /// <summary>SOAP endpoint, e.g. https://ws.eoddata.com/data.asmx</summary>
    public string WebServiceUrl { get; init; } = "https://ws.eoddata.com/data.asmx";

    public string Username { get; init; } = "";

    public string Password { get; init; } = "";

    /// <summary>Used when a configured symbol entry omits <see cref="EodSymbolEntry.Exchange"/>.</summary>
    public string DefaultExchange { get; init; } = "NASDAQ";

    /// <summary>Daily period code per EODData SOAP docs (e.g. d, w, m).</summary>
    public string Period { get; init; } = "d";

    public int LookbackDays { get; init; } = 365;

    public int SyncIntervalHours { get; init; } = 24;

    public int MinDelayBetweenRequestsMs { get; init; } = 1500;

    public int RequestTimeoutSeconds { get; init; } = 60;

    /// <summary>Explicit exchange/symbol pairs. If empty and <see cref="Enabled"/> is true, symbols fall back to <c>MarketData:Symbols</c> with <see cref="DefaultExchange"/>.</summary>
    public EodSymbolEntry[] Symbols { get; init; } = Array.Empty<EodSymbolEntry>();

    public int MaxBarsPerQuery { get; init; } = 10_000;

    public int MaxSymbolsPerSync { get; init; } = 100;

    /// <summary>Default row cap for <c>GET /api/v1/eod/bars/{symbol}</c>.</summary>
    public int MaxReadRows { get; init; } = 5000;
}

internal sealed class EodSymbolEntry
{
    public string Exchange { get; init; } = "";

    public string Symbol { get; init; } = "";
}
