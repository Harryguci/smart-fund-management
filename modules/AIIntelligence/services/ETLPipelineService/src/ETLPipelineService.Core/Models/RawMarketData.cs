namespace ETLPipelineService.Core.Models;

public record RawMarketData
{
    public string Symbol { get; init; } = string.Empty;
    public DateTime BarDate { get; init; }
    public decimal Open { get; init; }
    public decimal High { get; init; }
    public decimal Low { get; init; }
    public decimal Close { get; init; }
    public long? Volume { get; init; }
}
