using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AccountingService.Application.Contracts.Accounting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AccountingService.Application.Accounting;

/// <summary>
/// Daily NAV auto-calculation worker. Triggers NAV calculation for all active funds
/// at a configurable time of day (default: 17:00 local time).
/// </summary>
public class NavAutoCalculationWorker : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly INavCalculatorService _navCalculator;
    private readonly ILogger<NavAutoCalculationWorker> _logger;
    private readonly TimeSpan _runTime;

    public NavAutoCalculationWorker(
        IConfiguration configuration,
        INavCalculatorService navCalculator,
        ILogger<NavAutoCalculationWorker> logger)
    {
        _configuration = configuration;
        _navCalculator = navCalculator;
        _logger = logger;
        var raw = configuration["NavAuto:Schedule"] ?? "17:00";
        _runTime = TimeSpan.TryParse(raw, out var parsed) ? parsed : new TimeSpan(17, 0, 0);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NavAutoCalculationWorker started (schedule: {RunTime})", _runTime);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var nextRun = DateTime.Today.Add(_runTime);
            if (now >= nextRun)
                nextRun = nextRun.AddDays(1);

            var delay = nextRun - now;
            _logger.LogInformation("Next NAV auto-run scheduled for {NextRun:yyyy-MM-dd HH:mm:ss} (in {Delay})", nextRun, delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
                await RunCalculationsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NavAutoCalculationWorker iteration failed");
            }
        }
    }

    private async Task RunCalculationsAsync(CancellationToken ct)
    {
        var connectionString = _configuration.GetConnectionString("AccountingService")
            ?? throw new InvalidOperationException("Missing connection string: AccountingService");
        var tradingDate = DateTime.Today;

        var funds = await LoadActiveFundsAsync(connectionString, ct);
        _logger.LogInformation(
            "Running NAV auto-calculation for {Count} funds on {Date:yyyy-MM-dd}",
            funds.Count,
            tradingDate);

        int success = 0, failed = 0;
        foreach (var fundCode in funds)
        {
            try
            {
                await _navCalculator.CalculateNavAsync(tradingDate, fundId: null, fundCode);
                success++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NAV calculation failed for fund {FundCode}", fundCode);
                failed++;
            }
        }

        _logger.LogInformation(
            "NAV auto-calculation complete: {Success} succeeded, {Failed} failed out of {Total} funds",
            success,
            failed,
            funds.Count);
    }

    private static async Task<List<string>> LoadActiveFundsAsync(
        string connectionString,
        CancellationToken ct)
    {
        var funds = new List<string>();
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = new NpgsqlCommand(
            @"SELECT fund_id FROM fund_balance.fund_admin_summaries WHERE is_deleted = false ORDER BY fund_id",
            conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            funds.Add(reader.GetString(0));
        }

        return funds;
    }
}