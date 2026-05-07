using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperSymbolRepository : ISymbolRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperSymbolRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<SymbolConfig>> GetActiveSymbolsAsync(CancellationToken ct)
    {
        const string sql = """
            select symbol as Symbol,
                   is_active as IsActive,
                   polling_tier as PollingTier,
                   coalesce(provider_name, '') as ProviderName,
                   created_at as CreatedAt
            from market_data.market_symbols
            where is_active = true
            order by symbol asc
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<SymbolConfig>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<SymbolConfig>> GetAllSymbolsAsync(CancellationToken ct)
    {
        const string sql = """
            select symbol as Symbol,
                   is_active as IsActive,
                   polling_tier as PollingTier,
                   coalesce(provider_name, '') as ProviderName,
                   created_at as CreatedAt
            from market_data.market_symbols
            order by symbol asc
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<SymbolConfig>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task UpsertSymbolAsync(string symbol, bool isActive, string pollingTier, string? providerName, CancellationToken ct)
    {
        const string sql = """
            insert into market_data.market_symbols(symbol, is_active, polling_tier, provider_name)
            values (@symbol, @isActive, @pollingTier, @providerName)
            on conflict (symbol)
            do update set is_active = excluded.is_active,
                          polling_tier = excluded.polling_tier,
                          provider_name = excluded.provider_name
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(sql, new { symbol, isActive, pollingTier, providerName }, cancellationToken: ct));
    }

    public async Task DeleteSymbolAsync(string symbol, CancellationToken ct)
    {
        const string sql = """
            delete from market_data.market_symbols
            where symbol = @symbol
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
    }
}

