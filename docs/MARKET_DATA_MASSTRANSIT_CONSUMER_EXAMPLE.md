# MassTransit consumer example for `SFMS.MarketData`

This is a copy/paste starting point for a .NET service that consumes **raw JSON** messages from the `SFMS.MarketData` **topic** exchange published by `MarketDataService`.

## Example: consume all quote updates

### 1) Event contract (DTO)

```csharp
public sealed record MarketQuoteUpdatedEvent
{
    public string EventType { get; init; } = "market.quote.updated";
    public string Symbol { get; init; } = default!;
    public string Currency { get; init; } = "USD";
    public decimal LastPrice { get; init; }
    public decimal? Bid { get; init; }
    public decimal? Ask { get; init; }
    public long? Volume { get; init; }
    public DateTimeOffset TsUtc { get; init; }
    public DateTimeOffset? ProviderTsUtc { get; init; }
    public string Provider { get; init; } = "unknown";
    public long? Sequence { get; init; }
    public DateTimeOffset IngestedAt { get; init; }
    public Guid IngestId { get; init; }
}
```

### 2) Consumer

```csharp
using MassTransit;

public sealed class MarketQuoteUpdatedConsumer : IConsumer<MarketQuoteUpdatedEvent>
{
    private readonly ILogger<MarketQuoteUpdatedConsumer> _logger;

    public MarketQuoteUpdatedConsumer(ILogger<MarketQuoteUpdatedConsumer> logger) => _logger = logger;

    public Task Consume(ConsumeContext<MarketQuoteUpdatedEvent> context)
    {
        _logger.LogInformation(
            "Quote updated: {Symbol} {Price} @ {TsUtc} (provider={Provider})",
            context.Message.Symbol,
            context.Message.LastPrice,
            context.Message.TsUtc,
            context.Message.Provider);

        return Task.CompletedTask;
    }
}
```

### 3) MassTransit + RabbitMQ configuration (Program.cs)

This mirrors the pattern already used by ComplianceService for AI sentiment events (`UseRawJsonDeserializer` + explicit bind).

```csharp
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<MarketQuoteUpdatedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "sfms", h =>
        {
            h.Username("sfms");
            h.Password("changeme_rabbit");
        });

        cfg.ReceiveEndpoint("marketdata-quote-updates", e =>
        {
            e.ConfigureConsumeTopology = false;
            e.UseRawJsonDeserializer();

            if (e is IRabbitMqReceiveEndpointConfigurator rabbit)
            {
                rabbit.Bind("SFMS.MarketData", x =>
                {
                    x.ExchangeType = "topic";
                    x.RoutingKey = "market.quote.updated.#";
                });
            }

            e.ConfigureConsumer<MarketQuoteUpdatedConsumer>(context);
        });
    });
});
```

## Notes
- Exchange name is configured in `MarketDataService` under `RabbitMQ:Exchange` and defaults to `SFMS.MarketData`.\n+- Routing keys are `market.quote.updated.{SYMBOL}`.\n+- The publisher sends `ContentType=application/json` and **does not** wrap messages in a MassTransit envelope.\n+
