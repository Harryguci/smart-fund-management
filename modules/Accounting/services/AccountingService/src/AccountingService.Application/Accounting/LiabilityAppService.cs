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
using Volo.Abp.Domain.Repositories;

namespace AccountingService.Application.Accounting;

[RemoteService(IsEnabled = false)]
public class LiabilityAppService : ApplicationService, ILiabilityAppService
{
    private readonly IRepository<Liability, Guid> _liabilityRepository;
    private readonly string _connectionString;
    private readonly IOptions<LiabilityAccrualOptions> _accrualOptions;

    public LiabilityAppService(
        IRepository<Liability, Guid> liabilityRepository,
        IConfiguration configuration,
        IOptions<LiabilityAccrualOptions> accrualOptions)
    {
        _liabilityRepository = liabilityRepository;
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

        await using (var conn = new NpgsqlConnection(_connectionString))
        {
            await conn.OpenAsync();
            await AccountingFundEnsurer.EnsureExistsAsync(conn, fundId, fundCode);
        }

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

        await _liabilityRepository.InsertAsync(entity, autoSave: true);
        return MapToDto(entity, fundCode);
    }

    public async Task<LiabilityDto> UpdateAsync(Guid id, UpdateLiabilityDto input)
    {
        var entity = await _liabilityRepository.GetAsync(id);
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

        await _liabilityRepository.UpdateAsync(entity, autoSave: true);
        var fundCode = await ResolveFundCodeAsync(entity.FundId, null);
        return MapToDto(entity, fundCode);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _liabilityRepository.DeleteAsync(id);
    }

    public async Task<LiabilityDto> GetAsync(Guid id)
    {
        var entity = await _liabilityRepository.GetAsync(id);
        var fundCode = await ResolveFundCodeAsync(entity.FundId, null);
        return MapToDto(entity, fundCode);
    }

    public async Task<PagedResultDto<LiabilityDto>> GetListAsync(LiabilityListQueryDto input)
    {
        var fundId = input.FundId;
        if (!fundId.HasValue && !string.IsNullOrWhiteSpace(input.FundCode))
            fundId = await ResolveFundIdAsync(null, input.FundCode);

        var queryable = await _liabilityRepository.GetQueryableAsync();
        var query = queryable.Where(x => !x.IsDeleted);

        if (fundId.HasValue && fundId.Value != Guid.Empty)
            query = query.Where(x => x.FundId == fundId.Value);

        if (!string.IsNullOrWhiteSpace(input.LiabilityType))
            query = query.Where(x => x.LiabilityType == input.LiabilityType);

        if (!string.IsNullOrWhiteSpace(input.Status))
            query = query.Where(x => x.Status == input.Status);
        else if (input.UnpaidOnly)
            query = query.Where(x => x.Status != LiabilityStatus.Paid);

        if (input.AccruedFrom.HasValue)
        {
            var from = DateTime.SpecifyKind(input.AccruedFrom.Value.Date, DateTimeKind.Utc);
            query = query.Where(x => x.AccruedDate >= from);
        }

        if (input.AccruedTo.HasValue)
        {
            var toExclusive = DateTime.SpecifyKind(input.AccruedTo.Value.Date, DateTimeKind.Utc).AddDays(1);
            query = query.Where(x => x.AccruedDate < toExclusive);
        }
        else if (input.AsOfDate.HasValue)
        {
            var asOfExclusive = DateTime.SpecifyKind(input.AsOfDate.Value.Date, DateTimeKind.Utc).AddDays(1);
            query = query.Where(x => x.AccruedDate < asOfExclusive);
        }

        var total = query.LongCount();
        var max = Math.Clamp(input.MaxResultCount, 1, 500);
        var skip = Math.Max(0, input.SkipCount);

        var items = query
            .OrderByDescending(x => x.AccruedDate)
            .ThenBy(x => x.LiabilityType)
            .Skip(skip)
            .Take(max)
            .ToList();

        var fundCode = fundId.HasValue ? await ResolveFundCodeAsync(fundId.Value, input.FundCode) : input.FundCode ?? string.Empty;
        var dtos = items.Select(x => MapToDto(x, fundCode)).ToList();
        return new PagedResultDto<LiabilityDto>(total, dtos);
    }

    public async Task<LiabilityDto> MarkPaidAsync(Guid id)
    {
        var entity = await _liabilityRepository.GetAsync(id);
        entity.Status = LiabilityStatus.Paid;
        await _liabilityRepository.UpdateAsync(entity, autoSave: true);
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
}
