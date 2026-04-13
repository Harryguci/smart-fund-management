namespace MarketDataService.Api.Infrastructure;

internal sealed record MarketPriceOverrideAppliedEvent
{
    public string Symbol { get; init; } = "";

    public decimal OverridePrice { get; init; }

    public decimal ReferencePrice { get; init; }

    public string? Reason { get; init; }

    public string? UserSub { get; init; }

    public DateTimeOffset AtUtc { get; init; }
}

internal sealed record MarketPriceOverrideRemovedEvent
{
    public string Symbol { get; init; } = "";

    public string? UserSub { get; init; }

    public DateTimeOffset AtUtc { get; init; }
}
