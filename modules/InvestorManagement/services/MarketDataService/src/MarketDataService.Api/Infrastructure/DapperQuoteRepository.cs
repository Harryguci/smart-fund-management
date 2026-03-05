using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperQuoteRepository : IQuoteRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperQuoteRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task InsertQuoteAsync(NormalizedQuote quote, Guid ingestId, CancellationToken ct)
    {
        const string sql = """
            insert into market_data.market_quotes
              (symbol, ts_utc, last_price, bid, ask, volume, currency, provider, provider_ts_utc, sequence, ingest_id)
            values
              (@symbol, @tsUtc, @lastPrice, @bid, @ask, @volume, @currency, @provider, @providerTsUtc, @sequence, @ingestId)
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    symbol = quote.Symbol,
                    tsUtc = quote.TsUtc,
                    lastPrice = quote.LastPrice,
                    bid = quote.Bid,
                    ask = quote.Ask,
                    volume = quote.Volume,
                    currency = quote.Currency,
                    provider = quote.Provider,
                    providerTsUtc = quote.ProviderTsUtc,
                    sequence = quote.Sequence,
                    ingestId
                },
                cancellationToken: ct));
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
}

