using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperPriceOverrideRepository : IPriceOverrideRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperPriceOverrideRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyDictionary<string, decimal>> GetOverridePricesForSymbolsAsync(
        IReadOnlyList<string> symbols,
        CancellationToken ct)
    {
        var dict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        if (symbols.Count == 0)
        {
            return dict;
        }

        const string sql = """
            select symbol, override_price as OverridePrice
            from market_data.price_overrides
            where symbol = any(@symbols)
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<(string Symbol, decimal OverridePrice)>(
            new CommandDefinition(sql, new { symbols = symbols.ToArray() }, cancellationToken: ct));

        foreach (var row in rows)
        {
            dict[row.Symbol.ToUpperInvariant()] = row.OverridePrice;
        }

        return dict;
    }

    public async Task<PriceOverrideRow?> GetRowAsync(string symbol, CancellationToken ct)
    {
        const string sql = """
            select
              symbol as Symbol,
              override_price as OverridePrice,
              reason as Reason,
              created_by_sub as CreatedBySub,
              updated_at as UpdatedAtUtc
            from market_data.price_overrides
            where symbol = @symbol
            """;

        await using var connection = _connectionFactory();
        return await connection.QuerySingleOrDefaultAsync<PriceOverrideRow>(
            new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
    }

    public async Task UpsertAsync(
        string symbol,
        decimal overridePrice,
        string? reason,
        string? createdBySub,
        CancellationToken ct)
    {
        const string sql = """
            insert into market_data.price_overrides (symbol, override_price, reason, created_by_sub, updated_at)
            values (@symbol, @overridePrice, @reason, @createdBySub, now())
            on conflict (symbol) do update set
              override_price = excluded.override_price,
              reason = excluded.reason,
              created_by_sub = excluded.created_by_sub,
              updated_at = now()
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { symbol, overridePrice, reason, createdBySub },
                cancellationToken: ct));
    }

    public async Task DeleteAsync(string symbol, CancellationToken ct)
    {
        const string sql = "delete from market_data.price_overrides where symbol = @symbol";

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
    }
}
