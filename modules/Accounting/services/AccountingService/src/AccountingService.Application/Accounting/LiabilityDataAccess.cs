using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Domain.Accounting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AccountingService.Application.Accounting;

internal static class LiabilityDataAccess
{
    internal sealed class LiabilityRow
    {
        public Guid Id { get; init; }
        public Guid FundId { get; init; }
        public string LiabilityType { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public string Currency { get; init; } = "VND";
        public DateTime AccruedDate { get; init; }
        public DateTime? DueDate { get; init; }
        public string Status { get; init; } = string.Empty;
        public string? Notes { get; init; }
    }

    public static async Task<(decimal Total, List<LiabilityLineDto> Lines)> LoadForNavAsync(
        NpgsqlConnection conn,
        Guid fundId,
        DateTime tradingDate,
        IOptions<LiabilityAccrualOptions> options,
        CancellationToken cancellationToken = default)
    {
        var lines = await LoadRowsAsync(conn, fundId, tradingDate, options, unpaidOnly: true, cancellationToken);
        var dtos = lines.ConvertAll(MapToLineDto);
        var total = dtos.Count == 0 ? 0m : dtos.Aggregate(0m, (sum, row) => sum + row.Amount);
        return (total, dtos);
    }

    public static async Task<List<LiabilityRow>> LoadRowsAsync(
        NpgsqlConnection conn,
        Guid fundId,
        DateTime tradingDate,
        IOptions<LiabilityAccrualOptions> options,
        bool unpaidOnly,
        CancellationToken cancellationToken = default)
    {
        var list = new List<LiabilityRow>();
        var endExclusive = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc).AddDays(1);

        var dateFilter = options.Value.UseOutstandingAsOfDate
            ? @"""AccruedDate"" < @endExclusive"
            : @"""AccruedDate"" >= @start AND ""AccruedDate"" < @endExclusive";

        var start = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc);
        var statusFilter = unpaidOnly ? @" AND COALESCE(""Status"", '') <> 'Paid'" : string.Empty;

        try
        {
            await using var cmd = new NpgsqlCommand(
                $@"
SELECT ""Id"", ""FundId"", ""LiabilityType"", ""Amount"", ""Currency"",
       ""AccruedDate"", ""DueDate"", ""Status"", ""ExtraProperties""
FROM accounting.""Liabilities""
WHERE ""FundId"" = @fid
  AND {dateFilter}
  {statusFilter}
  AND COALESCE(""IsDeleted"", FALSE) = FALSE
ORDER BY ""AccruedDate"", ""LiabilityType""",
                conn);

            cmd.Parameters.AddWithValue("fid", fundId);
            cmd.Parameters.AddWithValue("endExclusive", endExclusive);
            if (!options.Value.UseOutstandingAsOfDate)
                cmd.Parameters.AddWithValue("start", start);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(new LiabilityRow
                {
                    Id = reader.GetGuid(0),
                    FundId = reader.GetGuid(1),
                    LiabilityType = reader.GetString(2),
                    Amount = reader.GetDecimal(3),
                    Currency = reader.IsDBNull(4) ? "VND" : reader.GetString(4),
                    AccruedDate = reader.GetDateTime(5),
                    DueDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    Status = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                    Notes = reader.IsDBNull(8) ? null : reader.GetString(8)
                });
            }
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            return list;
        }

        return list;
    }

    public static LiabilityLineDto MapToLineDto(LiabilityRow row) => new()
    {
        Id = row.Id,
        LiabilityType = row.LiabilityType,
        DisplayName = LiabilityTypes.DisplayName(row.LiabilityType),
        Amount = row.Amount,
        Currency = row.Currency,
        AccruedDate = row.AccruedDate,
        Status = row.Status,
        Basis = row.Notes
    };
}
