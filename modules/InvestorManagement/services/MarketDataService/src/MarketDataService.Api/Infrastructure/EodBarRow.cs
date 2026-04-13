namespace MarketDataService.Api.Infrastructure;

internal sealed class EodBarRow
{
    public string Provider { get; init; } = "eoddata";

    public string Exchange { get; init; } = "";

    public string Symbol { get; init; } = "";

    public DateTime BarDate { get; init; }

    public decimal Open { get; init; }

    public decimal High { get; init; }

    public decimal Low { get; init; }

    public decimal Close { get; init; }

    public long? Volume { get; init; }

    public string? Currency { get; init; }

    public DateTimeOffset? SourceTsUtc { get; init; }
}
