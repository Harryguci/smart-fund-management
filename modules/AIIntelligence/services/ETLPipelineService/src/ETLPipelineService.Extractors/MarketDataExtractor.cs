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
        const string sql = @"
            SELECT 
                symbol as Symbol, 
                bar_date as BarDate, 
                open as Open, 
                high as High, 
                low as Low, 
                close as Close, 
                volume as Volume
            FROM eod_bars
            ORDER BY bar_date DESC";

        using var reader = await connection.ExecuteReaderAsync(sql);
        var rowParser = reader.GetRowParser<RawMarketData>();

        while (await reader.ReadAsync(ct))
        {
            yield return rowParser(reader);
        }

        _logger.LogInformation("Extraction completed");
    }
}
