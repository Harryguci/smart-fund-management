using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperQuoteRepository : IQuoteRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly ILogger<DapperQuoteRepository> _logger;

    public DapperQuoteRepository(Func<NpgsqlConnection> connectionFactory, ILogger<DapperQuoteRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InsertQuoteAsync(NormalizedQuote quote, Guid ingestId, CancellationToken ct)
    {

        const string sql = """
            insert into market_data.market_quotes
              (symbol, ts_utc, last_price, bid, ask, volume, currency, provider, provider_ts_utc, sequence, ingest_id)
            values
              (@symbol, @ts_utc, @last_price, @bid, @ask, @volume, @currency, @provider, @provider_ts_utc, @sequence, @ingest_id)

            """;

        await using var connection = _connectionFactory();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    symbol = quote.Symbol,
                    ts_utc = quote.TsUtc,
                    last_price = quote.LastPrice,
                    bid = quote.Bid,
                    ask = quote.Ask,
                    volume = quote.Volume,
                    currency = quote.Currency,
                    provider = quote.Provider,
                    provider_ts_utc = quote.ProviderTsUtc,
                    sequence = quote.Sequence,
                    ingest_id = ingestId
                },

                cancellationToken: ct));

        _logger.LogInformation("Inserted quote for {Symbol}, affected rows: {Count}", quote.Symbol, affected);
    }


    public async Task<NormalizedQuote?> GetLatestQuoteAsync(string symbol, CancellationToken ct)
    {
        const string sql = """
            select
                symbol as Symbol,
                currency as Currency,
                last_price as LastPrice,
                bid as Bid,
                ask as Ask,
                volume as Volume,
                ts_utc as TsUtc,
                provider_ts_utc as ProviderTsUtc,
                provider as Provider,
                sequence as Sequence
            from market_data.market_quotes
            where symbol = @symbol
            order by ts_utc desc
            limit 1
            """;

        await using var connection = _connectionFactory();
        return await connection.QuerySingleOrDefaultAsync<NormalizedQuote>(
            new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<NormalizedQuote>> GetQuoteHistoryAsync(
        string symbol,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int limit,
        CancellationToken ct)
    {
        const string sql = """
            select
                symbol as Symbol,
                currency as Currency,
                last_price as LastPrice,
                bid as Bid,
                ask as Ask,
                volume as Volume,
                ts_utc as TsUtc,
                provider_ts_utc as ProviderTsUtc,
                provider as Provider,
                sequence as Sequence
            from market_data.market_quotes
            where symbol = @symbol
              and (@fromUtc is null or ts_utc >= @fromUtc)
              and (@toUtc is null or ts_utc <= @toUtc)
            order by ts_utc desc
            limit @limit
            """;

        limit = Math.Clamp(limit, 1, 100_000);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<NormalizedQuote>(
            new CommandDefinition(
                sql,
                new { symbol, fromUtc, toUtc, limit },
                cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyDictionary<string, NormalizedQuote?>> GetPriorQuotesBeforeAsync(
        IReadOnlyList<(string Symbol, DateTimeOffset BeforeUtc)> keys,
        CancellationToken ct)
    {
        var result = new Dictionary<string, NormalizedQuote?>(StringComparer.OrdinalIgnoreCase);
        if (keys.Count == 0)
        {
            return result;
        }

        var symbols = keys.Select(k => k.Symbol).ToArray();
        var befores = keys.Select(k => k.BeforeUtc).ToArray();

        foreach (var (symbol, _) in keys)
        {
            result[symbol.ToUpperInvariant()] = null;
        }

        const string sql = """
            select
              s.symbol as PairSymbol,
              mq.symbol as Symbol,
              mq.currency as Currency,
              mq.last_price as LastPrice,
              mq.bid as Bid,
              mq.ask as Ask,
              mq.volume as Volume,
              mq.ts_utc as TsUtc,
              mq.provider_ts_utc as ProviderTsUtc,
              mq.provider as Provider,
              mq.sequence as Sequence
            from unnest(@symbols, @befores) as s(symbol, before_ts)
            inner join lateral (
              select *
              from market_data.market_quotes q
              where q.symbol = s.symbol and q.ts_utc < s.before_ts
              order by q.ts_utc desc
              limit 1
            ) mq on true
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<PriorQuoteSqlRow>(
            new CommandDefinition(sql, new { symbols, befores }, cancellationToken: ct));

        foreach (var row in rows)
        {
            result[row.PairSymbol.ToUpperInvariant()] = row.ToNormalized();
        }

        return result;
    }

    private sealed class PriorQuoteSqlRow
    {
        public string PairSymbol { get; init; } = "";

        public string Symbol { get; init; } = "";

        public string Currency { get; init; } = "";

        public decimal LastPrice { get; init; }

        public decimal? Bid { get; init; }

        public decimal? Ask { get; init; }

        public long? Volume { get; init; }

        public DateTimeOffset TsUtc { get; init; }

        public DateTimeOffset? ProviderTsUtc { get; init; }

        public string Provider { get; init; } = "";

        public long? Sequence { get; init; }

        public NormalizedQuote ToNormalized() => new()
        {
            Symbol = Symbol,
            Currency = Currency,
            LastPrice = LastPrice,
            Bid = Bid,
            Ask = Ask,
            Volume = Volume,
            TsUtc = TsUtc,
            ProviderTsUtc = ProviderTsUtc,
            Provider = Provider,
            Sequence = Sequence
        };
    }
}

