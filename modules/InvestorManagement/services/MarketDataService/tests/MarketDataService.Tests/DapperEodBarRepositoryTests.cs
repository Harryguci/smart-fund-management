using MarketDataService.Api.Infrastructure;
using Npgsql;
using Xunit;

namespace MarketDataService.Tests;

public sealed class DapperEodBarRepositoryTests
{
    [Fact]
    public async Task UpsertBarsAsync_does_not_open_connection_when_empty()
    {
        Func<NpgsqlConnection> factory = () => throw new InvalidOperationException("connection should not be opened");
        var repo = new DapperEodBarRepository(factory);
        await repo.UpsertBarsAsync(Array.Empty<EodBarRow>(), CancellationToken.None);
    }

    [Fact]
    public async Task GetBarsAsync_returns_empty_when_symbol_blank_without_connection()
    {
        Func<NpgsqlConnection> factory = () => throw new InvalidOperationException("connection should not be opened");
        var repo = new DapperEodBarRepository(factory);
        var rows = await repo.GetBarsAsync("  ", null, null, null, 10, CancellationToken.None);
        Assert.Empty(rows);
    }
}
