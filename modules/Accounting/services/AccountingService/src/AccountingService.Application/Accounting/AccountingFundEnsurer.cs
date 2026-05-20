using System;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace AccountingService.Application.Accounting;

internal static class AccountingFundEnsurer
{
    public static async Task EnsureExistsAsync(
        NpgsqlConnection conn,
        Guid fundId,
        string fundCode,
        string? fundName = null,
        CancellationToken cancellationToken = default)
    {
        var name = string.IsNullOrWhiteSpace(fundName) ? fundCode : fundName.Trim();
        try
        {
            await using var cmd = new NpgsqlCommand(
                @"
INSERT INTO accounting.""Funds"" (
  ""Id"", ""Code"", ""Name"", ""Currency"", ""IsActive"",
  ""ExtraProperties"", ""ConcurrencyStamp"", ""CreationTime"", ""IsDeleted""
) VALUES (
  @id, @code, @name, 'VND', TRUE,
  '{}', @stamp, @now, FALSE
)
ON CONFLICT (""Id"") DO NOTHING",
                conn);
            cmd.Parameters.AddWithValue("id", fundId);
            cmd.Parameters.AddWithValue("code", fundCode);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("stamp", Guid.NewGuid().ToString("N"));
            cmd.Parameters.AddWithValue("now", DateTime.UtcNow);
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
        }
    }
}
