using Dapper;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Extractors;

public class MarketDataExtractor : IExtractor<RawMarketData>
{
    private readonly string _connectionString;
    private readonly ILogger<MarketDataExtractor> _logger;

    public MarketDataExtractor(string connectionString, ILogger<MarketDataExtractor> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async IAsyncEnumerable<RawMarketData> ExtractAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        _logger.LogInformation("Starting extraction from MarketData database");

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        // Based on MarketDataService.Api.Infrastructure.EodBarRow
        // Pull from both historical bars and latest quotes to ensure we always have data to process
        const string sql = @"
            SELECT symbol, bar_date as BarDate, open_price as Open, high_price as High, low_price as Low, close_price as Close, volume as Volume
            FROM market_data.eod_bars
            UNION ALL
            SELECT symbol, ts_utc::date as BarDate, last_price as Open, last_price as High, last_price as Low, last_price as Close, volume as Volume
            FROM market_data.market_quotes
            ORDER BY BarDate DESC";



        using var reader = await connection.ExecuteReaderAsync(sql);
        var rowParser = reader.GetRowParser<RawMarketData>();

        while (await reader.ReadAsync(ct))
        {
            yield return rowParser(reader);
        }

        _logger.LogInformation("Extraction completed");
    }
}
