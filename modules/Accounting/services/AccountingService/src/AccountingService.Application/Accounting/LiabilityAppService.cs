using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Domain.Accounting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;

namespace AccountingService.Application.Accounting;

[RemoteService(IsEnabled = false)]
public class LiabilityAppService : ApplicationService, ILiabilityAppService
{
    private readonly string _connectionString;
    private readonly IOptions<LiabilityAccrualOptions> _accrualOptions;

    public LiabilityAppService(
        IConfiguration configuration,
        IOptions<LiabilityAccrualOptions> accrualOptions)
    {
        _connectionString = configuration.GetConnectionString("AccountingService")
            ?? throw new InvalidOperationException("Missing connection string: AccountingService");
        _accrualOptions = accrualOptions;
    }

    public Task<IReadOnlyList<LiabilityTypeCatalogItemDto>> GetTypeCatalogAsync()
    {
        IReadOnlyList<LiabilityTypeCatalogItemDto> items = LiabilityTypes.All
            .Select(code => new LiabilityTypeCatalogItemDto
            {
                Code = code,
                DisplayName = LiabilityTypes.DisplayName(code)
            })
            .ToList();
        return Task.FromResult(items);
    }

    public async Task<LiabilityDto> CreateAsync(CreateLiabilityDto input)
    {
        ValidateLiabilityType(input.LiabilityType);
        var fundId = await ResolveFundIdAsync(input.FundId, input.FundCode);
        var fundCode = await ResolveFundCodeAsync(fundId, input.FundCode);

        var entity = new Liability(
            Guid.NewGuid(),
            fundId,
            input.LiabilityType.Trim(),
            input.Amount,
            DateTime.SpecifyKind(input.AccruedDate.Date, DateTimeKind.Utc))
        {
            Currency = string.IsNullOrWhiteSpace(input.Currency) ? "VND" : input.Currency.Trim(),
            DueDate = input.DueDate.HasValue
                ? DateTime.SpecifyKind(input.DueDate.Value, DateTimeKind.Utc)
                : null,
            Status = string.IsNullOrWhiteSpace(input.Status) ? LiabilityStatus.Pending : input.Status.Trim()
        };

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await AccountingFundEnsurer.EnsureExistsAsync(conn, fundId, fundCode);
        await InsertLiabilityAsync(conn, entity);

        return MapToDto(entity, fundCode);
    }

    public async Task<LiabilityDto> UpdateAsync(Guid id, UpdateLiabilityDto input)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var entity = await LoadLiabilityAsync(conn, id);
        if (!string.IsNullOrWhiteSpace(input.LiabilityType))
        {
            ValidateLiabilityType(input.LiabilityType);
            entity.LiabilityType = input.LiabilityType.Trim();
        }

        if (input.Amount.HasValue)
            entity.Amount = input.Amount.Value;
        if (!string.IsNullOrWhiteSpace(input.Currency))
            entity.Currency = input.Currency.Trim();
        if (input.AccruedDate.HasValue)
            entity.AccruedDate = DateTime.SpecifyKind(input.AccruedDate.Value.Date, DateTimeKind.Utc);
        if (input.DueDate.HasValue)
            entity.DueDate = DateTime.SpecifyKind(input.DueDate.Value, DateTimeKind.Utc);
        if (!string.IsNullOrWhiteSpace(input.Status))
            entity.Status = input.Status.Trim();

        await UpdateLiabilityAsync(conn, entity);
        var fundCode = await ResolveFundCodeAsync(entity.FundId, null);
        return MapToDto(entity, fundCode);
    }

    public async Task DeleteAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await SoftDeleteLiabilityAsync(conn, id);
    }

    public async Task<LiabilityDto> GetAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var entity = await LoadLiabilityAsync(conn, id);
        var fundCode = await ResolveFundCodeAsync(entity.FundId, null);
        return MapToDto(entity, fundCode);
    }

    public async Task<PagedResultDto<LiabilityDto>> GetListAsync(LiabilityListQueryDto input)
    {
        var fundId = input.FundId;
        if (!fundId.HasValue && !string.IsNullOrWhiteSpace(input.FundCode))
            fundId = await ResolveFundIdAsync(null, input.FundCode);

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var whereClauses = new List<string>
        {
            @"COALESCE(l.""IsDeleted"", FALSE) = FALSE"
        };
        var parameters = new List<NpgsqlParameter>();

        if (fundId.HasValue && fundId.Value != Guid.Empty)
        {
            whereClauses.Add(@"l.""FundId"" = @fundId");
            parameters.Add(new NpgsqlParameter("fundId", fundId.Value));
        }

        if (!string.IsNullOrWhiteSpace(input.Status))
        {
            whereClauses.Add(@"l.""Status"" = @status");
            parameters.Add(new NpgsqlParameter("status", input.Status.Trim()));
        }
        else if (input.UnpaidOnly)
        {
            whereClauses.Add(@"COALESCE(l.""Status"", '') <> @paidStatus");
            parameters.Add(new NpgsqlParameter("paidStatus", LiabilityStatus.Paid));
        }

        if (!string.IsNullOrWhiteSpace(input.LiabilityType))
        {
            whereClauses.Add(@"l.""LiabilityType"" = @liabilityType");
            parameters.Add(new NpgsqlParameter("liabilityType", input.LiabilityType.Trim()));
        }

        if (input.AccruedFrom.HasValue)
        {
            var from = DateTime.SpecifyKind(input.AccruedFrom.Value.Date, DateTimeKind.Utc);
            whereClauses.Add(@"l.""AccruedDate"" >= @accruedFrom");
            parameters.Add(new NpgsqlParameter("accruedFrom", from));
        }

        if (input.AccruedTo.HasValue)
        {
            var toExclusive = DateTime.SpecifyKind(input.AccruedTo.Value.Date, DateTimeKind.Utc).AddDays(1);
            whereClauses.Add(@"l.""AccruedDate"" < @accruedTo");
            parameters.Add(new NpgsqlParameter("accruedTo", toExclusive));
        }
        else if (input.AsOfDate.HasValue)
        {
            var asOfExclusive = DateTime.SpecifyKind(input.AsOfDate.Value.Date, DateTimeKind.Utc).AddDays(1);
            whereClauses.Add(@"l.""AccruedDate"" < @asOfDate");
            parameters.Add(new NpgsqlParameter("asOfDate", asOfExclusive));
        }

        var whereSql = string.Join(" AND ", whereClauses);
        var total = await CountLiabilitiesAsync(conn, whereSql, parameters);
        var max = Math.Clamp(input.MaxResultCount, 1, 500);
        var skip = Math.Max(0, input.SkipCount);
        var items = await ListLiabilitiesAsync(conn, whereSql, parameters, skip, max);
        var dtos = items
            .Select(x => MapToDto(x.Entity, x.FundCode))
            .ToList();
        return new PagedResultDto<LiabilityDto>(total, dtos);
    }

    public async Task<LiabilityDto> MarkPaidAsync(Guid id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var entity = await LoadLiabilityAsync(conn, id);
        entity.Status = LiabilityStatus.Paid;
        await UpdateLiabilityAsync(conn, entity);
        var fundCode = await ResolveFundCodeAsync(entity.FundId, null);
        return MapToDto(entity, fundCode);
    }

    public async Task<IReadOnlyList<LiabilityLineDto>> GetOutstandingForNavAsync(Guid fundId, DateTime tradingDate)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        var (_, lines) = await LiabilityDataAccess.LoadForNavAsync(
            conn, fundId, tradingDate, _accrualOptions);
        return lines;
    }

    private static void ValidateLiabilityType(string liabilityType)
    {
        if (string.IsNullOrWhiteSpace(liabilityType))
            throw new UserFriendlyException("LiabilityType is required.");

        if (!LiabilityTypes.All.Contains(liabilityType.Trim(), StringComparer.Ordinal))
            throw new UserFriendlyException($"Unknown liability type: {liabilityType}");
    }

    private static LiabilityDto MapToDto(Liability entity, string fundCode) => new()
    {
        Id = entity.Id,
        FundId = entity.FundId,
        FundCode = fundCode,
        LiabilityType = entity.LiabilityType,
        LiabilityTypeDisplay = LiabilityTypes.DisplayName(entity.LiabilityType),
        Amount = entity.Amount,
        Currency = entity.Currency,
        AccruedDate = entity.AccruedDate,
        DueDate = entity.DueDate,
        Status = entity.Status,
        Notes = null
    };

    private async Task<Guid> ResolveFundIdAsync(Guid? fundId, string? fundCode)
    {
        if (fundId.HasValue && fundId.Value != Guid.Empty)
            return fundId.Value;

        if (string.IsNullOrWhiteSpace(fundCode))
            throw new UserFriendlyException("FundId or FundCode is required.");

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var byCode = await TryLoadFundIdByCodeAsync(conn, fundCode.Trim());
        if (byCode.HasValue)
            return byCode.Value;

        return StableGuidFromFundKey(fundCode.Trim());
    }

    private async Task<string> ResolveFundCodeAsync(Guid fundId, string? hint)
    {
        if (!string.IsNullOrWhiteSpace(hint))
            return hint.Trim();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        try
        {
            await using var cmd = new NpgsqlCommand(
                @"SELECT ""Code"" FROM accounting.""Funds"" WHERE ""Id"" = @id LIMIT 1",
                conn);
            cmd.Parameters.AddWithValue("id", fundId);
            var scalar = await cmd.ExecuteScalarAsync();
            if (scalar is string code && !string.IsNullOrEmpty(code))
                return code;
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
        }

        await using var summaryCmd = new NpgsqlCommand(
            @"SELECT fund_id FROM fund_balance.fund_admin_summaries WHERE fund_id = @id LIMIT 1",
            conn);
        summaryCmd.Parameters.AddWithValue("id", fundId.ToString());
        var summaryId = await summaryCmd.ExecuteScalarAsync();
        if (summaryId is string s && !string.IsNullOrEmpty(s))
            return s;

        return fundId.ToString();
    }

    private static async Task<Guid?> TryLoadFundIdByCodeAsync(NpgsqlConnection conn, string code)
    {
        try
        {
            await using var cmd = new NpgsqlCommand(
                @"SELECT ""Id"" FROM accounting.""Funds"" WHERE ""Code"" = @code LIMIT 1",
                conn);
            cmd.Parameters.AddWithValue("code", code);
            var scalar = await cmd.ExecuteScalarAsync();
            return scalar is Guid g ? g : null;
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            return null;
        }
    }

    private static Guid StableGuidFromFundKey(string key)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes("sfms-accounting-fund:" + key.ToUpperInvariant()));
        return new Guid(bytes);
    }

    private static async Task InsertLiabilityAsync(NpgsqlConnection conn, Liability entity)
    {
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO accounting."Liabilities"
                ("Id", "FundId", "LiabilityType", "Amount", "Currency", "AccruedDate", "DueDate",
                 "Status", "ExtraProperties", "ConcurrencyStamp", "CreationTime", "IsDeleted")
            VALUES
                (@id, @fundId, @liabilityType, @amount, @currency, @accruedDate, @dueDate,
                 @status, @extraProperties, @concurrencyStamp, @creationTime, FALSE)
            """,
            conn);
        AddLiabilityParameters(cmd, entity);
        cmd.Parameters.AddWithValue("extraProperties", "{}");
        cmd.Parameters.AddWithValue("concurrencyStamp", Guid.NewGuid().ToString("N"));
        cmd.Parameters.AddWithValue("creationTime", DateTime.UtcNow);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task UpdateLiabilityAsync(NpgsqlConnection conn, Liability entity)
    {
        await using var cmd = new NpgsqlCommand(
            """
            UPDATE accounting."Liabilities"
            SET "FundId" = @fundId,
                "LiabilityType" = @liabilityType,
                "Amount" = @amount,
                "Currency" = @currency,
                "AccruedDate" = @accruedDate,
                "DueDate" = @dueDate,
                "Status" = @status,
                "LastModificationTime" = @lastModificationTime
            WHERE "Id" = @id
              AND COALESCE("IsDeleted", FALSE) = FALSE
            """,
            conn);
        AddLiabilityParameters(cmd, entity);
        cmd.Parameters.AddWithValue("lastModificationTime", DateTime.UtcNow);
        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0)
            throw new EntityNotFoundException(typeof(Liability), entity.Id);
    }

    private static async Task SoftDeleteLiabilityAsync(NpgsqlConnection conn, Guid id)
    {
        await using var cmd = new NpgsqlCommand(
            """
            UPDATE accounting."Liabilities"
            SET "IsDeleted" = TRUE,
                "DeletionTime" = @deletionTime
            WHERE "Id" = @id
              AND COALESCE("IsDeleted", FALSE) = FALSE
            """,
            conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("deletionTime", DateTime.UtcNow);
        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0)
            throw new EntityNotFoundException(typeof(Liability), id);
    }

    private static async Task<Liability> LoadLiabilityAsync(NpgsqlConnection conn, Guid id)
    {
        await using var cmd = new NpgsqlCommand(
            """
            SELECT "Id", "FundId", "LiabilityType", "Amount", "Currency", "AccruedDate", "DueDate", "Status"
            FROM accounting."Liabilities"
            WHERE "Id" = @id
              AND COALESCE("IsDeleted", FALSE) = FALSE
            LIMIT 1
            """,
            conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new EntityNotFoundException(typeof(Liability), id);

        return MapLiability(reader);
    }

    private static async Task<long> CountLiabilitiesAsync(
        NpgsqlConnection conn,
        string whereSql,
        IReadOnlyCollection<NpgsqlParameter> parameters)
    {
        await using var cmd = new NpgsqlCommand(
            $"""
            SELECT COUNT(*)
            FROM accounting."Liabilities" l
            WHERE {whereSql}
            """,
            conn);
        AddParameters(cmd, parameters);
        return (long)(await cmd.ExecuteScalarAsync() ?? 0L);
    }

    private static async Task<List<(Liability Entity, string FundCode)>> ListLiabilitiesAsync(
        NpgsqlConnection conn,
        string whereSql,
        IReadOnlyCollection<NpgsqlParameter> parameters,
        int skip,
        int max)
    {
        await using var cmd = new NpgsqlCommand(
            $"""
            SELECT l."Id",
                   l."FundId",
                   l."LiabilityType",
                   l."Amount",
                   l."Currency",
                   l."AccruedDate",
                   l."DueDate",
                   l."Status",
                   COALESCE(f."Code", l."FundId"::text) AS "FundCode"
            FROM accounting."Liabilities" l
            LEFT JOIN accounting."Funds" f
                ON f."Id" = l."FundId"
            WHERE {whereSql}
            ORDER BY l."AccruedDate" DESC, l."LiabilityType"
            OFFSET @skip
            LIMIT @max
            """,
            conn);
        AddParameters(cmd, parameters);
        cmd.Parameters.AddWithValue("skip", skip);
        cmd.Parameters.AddWithValue("max", max);

        var items = new List<(Liability Entity, string FundCode)>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add((MapLiability(reader), reader.GetString(8)));

        return items;
    }

    private static Liability MapLiability(NpgsqlDataReader reader)
    {
        return new Liability(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetDateTime(5))
        {
            Currency = reader.IsDBNull(4) ? "VND" : reader.GetString(4),
            DueDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            Status = reader.IsDBNull(7) ? LiabilityStatus.Pending : reader.GetString(7)
        };
    }

    private static void AddLiabilityParameters(NpgsqlCommand cmd, Liability entity)
    {
        cmd.Parameters.AddWithValue("id", entity.Id);
        cmd.Parameters.AddWithValue("fundId", entity.FundId);
        cmd.Parameters.AddWithValue("liabilityType", entity.LiabilityType);
        cmd.Parameters.AddWithValue("amount", entity.Amount);
        cmd.Parameters.AddWithValue("currency", entity.Currency);
        cmd.Parameters.AddWithValue("accruedDate", entity.AccruedDate);
        cmd.Parameters.AddWithValue("dueDate", (object?)entity.DueDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", entity.Status);
    }

    private static void AddParameters(NpgsqlCommand cmd, IEnumerable<NpgsqlParameter> parameters)
    {
        foreach (var parameter in parameters)
            cmd.Parameters.AddWithValue(parameter.ParameterName, parameter.Value ?? DBNull.Value);
    }
}
