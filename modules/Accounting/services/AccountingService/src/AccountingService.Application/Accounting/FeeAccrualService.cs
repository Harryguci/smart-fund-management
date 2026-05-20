using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AccountingService.Domain.Accounting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace AccountingService.Application.Accounting;

public interface IFeeAccrualService
{
    Task AccrueAllFundsAsync(DateTime tradingDate, CancellationToken cancellationToken = default);
}

public class FeeAccrualOptions
{
    public const string SectionName = "FeeAccrual";

    public bool Enabled { get; set; } = true;
    public decimal DefaultManagementFeeRateAnnual { get; set; } = 0.0175m;
    public decimal DefaultCustodianFeeRateAnnual { get; set; } = 0.0008m;
    public decimal DefaultAdminFeeRateAnnual { get; set; }
    public decimal DefaultAuditorFeeRateAnnual { get; set; }
    public int RedemptionSettlementDays { get; set; } = 3;
}

public class FeeAccrualService : IFeeAccrualService, ITransientDependency
{
    private readonly IRepository<Liability, Guid> _liabilityRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FeeAccrualService> _logger;
    private readonly string _connectionString;
    private readonly FeeAccrualOptions _options;

    public FeeAccrualService(
        IRepository<Liability, Guid> liabilityRepository,
        IConfiguration configuration,
        ILogger<FeeAccrualService> logger)
    {
        _liabilityRepository = liabilityRepository;
        _configuration = configuration;
        _logger = logger;
        _connectionString = configuration.GetConnectionString("AccountingService")
            ?? throw new InvalidOperationException("Missing connection string: AccountingService");
        _options = configuration.GetSection(FeeAccrualOptions.SectionName).Get<FeeAccrualOptions>()
                   ?? new FeeAccrualOptions();
    }

    public async Task AccrueAllFundsAsync(DateTime tradingDate, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return;

        var funds = await LoadActiveFundCodesAsync(cancellationToken);
        foreach (var fundCode in funds)
        {
            try
            {
                await AccrueFundAsync(fundCode, tradingDate, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fee accrual failed for fund {FundCode}", fundCode);
            }
        }
    }

    private async Task AccrueFundAsync(string fundCode, DateTime tradingDate, CancellationToken cancellationToken)
    {
        var fundId = await ResolveFundIdAsync(fundCode, cancellationToken);
        await using (var ensureConn = new NpgsqlConnection(_connectionString))
        {
            await ensureConn.OpenAsync(cancellationToken);
            await AccountingFundEnsurer.EnsureExistsAsync(ensureConn, fundId, fundCode, cancellationToken: cancellationToken);
        }

        var aum = await LoadAumAsync(fundCode, cancellationToken);
        if (aum <= 0m)
        {
            _logger.LogDebug("Skipping fee accrual for {FundCode}: AUM is zero", fundCode);
            return;
        }

        var schedule = await LoadFeeScheduleAsync(fundCode, tradingDate, cancellationToken);
        var accruedDate = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc);

        await UpsertDailyAccrualAsync(
            fundId,
            LiabilityTypes.ManagementFee,
            aum * schedule.ManagementFeeRateAnnual / 365m,
            accruedDate,
            $"Daily accrual {schedule.ManagementFeeRateAnnual:P4} p.a. on AUM {aum:N0}",
            cancellationToken);

        await UpsertDailyAccrualAsync(
            fundId,
            LiabilityTypes.CustodianFee,
            aum * schedule.CustodianFeeRateAnnual / 365m,
            accruedDate,
            $"Daily accrual {schedule.CustodianFeeRateAnnual:P4} p.a. on AUM {aum:N0}",
            cancellationToken);

        if (schedule.AdminFeeRateAnnual > 0m)
        {
            await UpsertDailyAccrualAsync(
                fundId,
                LiabilityTypes.AdminFee,
                aum * schedule.AdminFeeRateAnnual / 365m,
                accruedDate,
                "Daily admin fee accrual",
                cancellationToken);
        }

        if (schedule.AuditorFeeRateAnnual > 0m)
        {
            await UpsertDailyAccrualAsync(
                fundId,
                LiabilityTypes.AuditorFee,
                aum * schedule.AuditorFeeRateAnnual / 365m,
                accruedDate,
                "Daily auditor fee accrual",
                cancellationToken);
        }

        await SyncRedemptionPayableAsync(fundId, fundCode, tradingDate, cancellationToken);
    }

    private async Task SyncRedemptionPayableAsync(
        Guid fundId,
        string fundCode,
        DateTime tradingDate,
        CancellationToken cancellationToken)
    {
        var settlementDays = Math.Max(1, _options.RedemptionSettlementDays);
        var periodEnd = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc).AddDays(1);
        var periodStart = periodEnd.AddDays(-settlementDays);

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        decimal redemptionTotal;
        try
        {
            await using var cmd = new NpgsqlCommand(
                @"
SELECT COALESCE(SUM(amount), 0)
FROM fund_balance.certificate_movements
WHERE fund_id = @fundCode
  AND type = 'Redemption'
  AND occurred_at_utc >= @start
  AND occurred_at_utc < @end",
                conn);
            cmd.Parameters.AddWithValue("fundCode", fundCode);
            cmd.Parameters.AddWithValue("start", periodStart);
            cmd.Parameters.AddWithValue("end", periodEnd);
            var scalar = await cmd.ExecuteScalarAsync(cancellationToken);
            redemptionTotal = scalar is DBNull or null ? 0m : Convert.ToDecimal(scalar);
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            return;
        }

        var accruedDate = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc);
        await RemoveAutoAccrualForDayAsync(fundId, LiabilityTypes.RedemptionPayable, accruedDate, cancellationToken);

        if (redemptionTotal <= 0m)
            return;

        var liability = new Liability(
            Guid.NewGuid(),
            fundId,
            LiabilityTypes.RedemptionPayable,
            redemptionTotal,
            accruedDate)
        {
            Currency = "VND",
            Status = LiabilityStatus.Accrued,
            DueDate = accruedDate.AddDays(settlementDays)
        };

        await _liabilityRepository.InsertAsync(liability, autoSave: true, cancellationToken: cancellationToken);
        _logger.LogInformation(
            "Redemption payable {Amount} for fund {FundCode} on {Date:yyyy-MM-dd}",
            redemptionTotal,
            fundCode,
            tradingDate);
    }

    private async Task UpsertDailyAccrualAsync(
        Guid fundId,
        string liabilityType,
        decimal amount,
        DateTime accruedDate,
        string basis,
        CancellationToken cancellationToken)
    {
        if (amount <= 0m)
            return;

        amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        await RemoveAutoAccrualForDayAsync(fundId, liabilityType, accruedDate, cancellationToken);

        var liability = new Liability(
            Guid.NewGuid(),
            fundId,
            liabilityType,
            amount,
            accruedDate)
        {
            Currency = "VND",
            Status = LiabilityStatus.Accrued,
            DueDate = accruedDate.AddMonths(1)
        };

        await _liabilityRepository.InsertAsync(liability, autoSave: true, cancellationToken: cancellationToken);
    }

    private async Task RemoveAutoAccrualForDayAsync(
        Guid fundId,
        string liabilityType,
        DateTime accruedDate,
        CancellationToken cancellationToken)
    {
        var dayStart = accruedDate.Date;
        var dayEnd = dayStart.AddDays(1);
        var queryable = await _liabilityRepository.GetQueryableAsync();
        var existing = queryable
            .Where(x =>
                x.FundId == fundId
                && x.LiabilityType == liabilityType
                && x.AccruedDate >= dayStart
                && x.AccruedDate < dayEnd
                && x.Status == LiabilityStatus.Accrued)
            .ToList();

        foreach (var row in existing)
            await _liabilityRepository.DeleteAsync(row, cancellationToken: cancellationToken);
    }

    private sealed record FeeScheduleRates(
        decimal ManagementFeeRateAnnual,
        decimal CustodianFeeRateAnnual,
        decimal AdminFeeRateAnnual,
        decimal AuditorFeeRateAnnual);

    private async Task<FeeScheduleRates> LoadFeeScheduleAsync(
        string fundCode,
        DateTime tradingDate,
        CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        try
        {
            await using var cmd = new NpgsqlCommand(
                @"
SELECT ""ManagementFeeRateAnnual"", ""CustodianFeeRateAnnual"",
       ""AdminFeeRateAnnual"", ""AuditorFeeRateAnnual""
FROM accounting.""FundFeeSchedules""
WHERE ""FundCode"" = @code
  AND ""IsActive"" = TRUE
  AND ""EffectiveFrom"" <= @asOf
ORDER BY ""EffectiveFrom"" DESC
LIMIT 1",
                conn);
            cmd.Parameters.AddWithValue("code", fundCode);
            cmd.Parameters.AddWithValue("asOf", DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc).AddDays(1));
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return new FeeScheduleRates(
                    reader.GetDecimal(0),
                    reader.GetDecimal(1),
                    reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                    reader.IsDBNull(3) ? 0m : reader.GetDecimal(3));
            }
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
        }

        return new FeeScheduleRates(
            _options.DefaultManagementFeeRateAnnual,
            _options.DefaultCustodianFeeRateAnnual,
            _options.DefaultAdminFeeRateAnnual,
            _options.DefaultAuditorFeeRateAnnual);
    }

    private async Task<decimal> LoadAumAsync(string fundCode, CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new NpgsqlCommand(
            @"SELECT aum FROM fund_balance.fund_admin_summaries WHERE fund_id = @code AND is_deleted = false LIMIT 1",
            conn);
        cmd.Parameters.AddWithValue("code", fundCode);
        var scalar = await cmd.ExecuteScalarAsync(cancellationToken);
        return scalar is DBNull or null ? 0m : Convert.ToDecimal(scalar);
    }

    private async Task<List<string>> LoadActiveFundCodesAsync(CancellationToken cancellationToken)
    {
        var funds = new List<string>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand(
            @"SELECT fund_id FROM fund_balance.fund_admin_summaries WHERE is_deleted = false ORDER BY fund_id",
            conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            funds.Add(reader.GetString(0));
        return funds;
    }

    private async Task<Guid> ResolveFundIdAsync(string fundCode, CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        try
        {
            await using var cmd = new NpgsqlCommand(
                @"SELECT ""Id"" FROM accounting.""Funds"" WHERE ""Code"" = @code LIMIT 1",
                conn);
            cmd.Parameters.AddWithValue("code", fundCode);
            var scalar = await cmd.ExecuteScalarAsync(cancellationToken);
            if (scalar is Guid g)
                return g;
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
        }

        return StableGuidFromFundKey(fundCode);
    }

    private static Guid StableGuidFromFundKey(string key)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes("sfms-accounting-fund:" + key.ToUpperInvariant()));
        return new Guid(bytes);
    }
}
