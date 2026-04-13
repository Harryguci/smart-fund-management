using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperEodBarRepository : IEodBarRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperEodBarRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task UpsertBarsAsync(IReadOnlyList<EodBarRow> bars, CancellationToken ct)
    {
        if (bars.Count == 0) return;

        const string sql = """
            insert into market_data.eod_bars
              (provider, exchange, symbol, bar_date, open_price, high_price, low_price, close_price, volume, currency, source_ts_utc)
            values
              (@Provider, @Exchange, @Symbol, CAST(@BarDate AS date), @Open, @High, @Low, @Close, @Volume, @Currency, @SourceTsUtc)
            on conflict (provider, exchange, symbol, bar_date) do update set
              open_price = excluded.open_price,
              high_price = excluded.high_price,
              low_price = excluded.low_price,
              close_price = excluded.close_price,
              volume = excluded.volume,
              currency = excluded.currency,
              source_ts_utc = excluded.source_ts_utc,
              ingested_at = now()
            """;

        await using var connection = _connectionFactory();
        foreach (var b in bars)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new
                    {
                        b.Provider,
                        b.Exchange,
                        b.Symbol,
                        BarDate = b.BarDate.Date,
                        Open = b.Open,
                        High = b.High,
                        Low = b.Low,
                        Close = b.Close,
                        b.Volume,
                        b.Currency,
                        SourceTsUtc = b.SourceTsUtc
                    },
                    cancellationToken: ct));
        }
    }

    public async Task<IReadOnlyList<EodBarRow>> GetBarsAsync(
        string symbol,
        string? exchange,
        DateTime? fromUtcDate,
        DateTime? toUtcDate,
        int limit,
        CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 100_000);
        var sym = (symbol ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(sym)) return Array.Empty<EodBarRow>();

        var exchangeFilter = string.IsNullOrWhiteSpace(exchange)
            ? ""
            : " and exchange = @exchange ";

        var fromFilter = fromUtcDate is null ? "" : " and bar_date >= CAST(@fromDate AS date) ";
        var toFilter = toUtcDate is null ? "" : " and bar_date <= CAST(@toDate AS date) ";

        var sql = $"""
            select
              provider as Provider,
              exchange as Exchange,
              symbol as Symbol,
              bar_date as BarDate,
              open_price as Open,
              high_price as High,
              low_price as Low,
              close_price as Close,
              volume as Volume,
              currency as Currency,
              source_ts_utc as SourceTsUtc
            from market_data.eod_bars
            where symbol = @sym
            {exchangeFilter}
            {fromFilter}
            {toFilter}
            order by bar_date desc
            limit @limit
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<EodBarRow>(
            new CommandDefinition(
                sql,
                new
                {
                    sym,
                    exchange = string.IsNullOrWhiteSpace(exchange) ? null : exchange!.Trim().ToUpperInvariant(),
                    fromDate = fromUtcDate?.Date,
                    toDate = toUtcDate?.Date,
                    limit
                },
                cancellationToken: ct));

        return rows.ToList();
    }
}
