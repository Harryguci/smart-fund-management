using Microsoft.Extensions.Options;
using TradingService.Api.Contracts;
using TradingService.Api.Repositories;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// Background service that periodically checks for scheduled rebalancing
/// and threshold-based drift detection. Creates rebalance runs automatically
/// when conditions are met.
/// </summary>
internal sealed class RebalanceSchedulerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RebalanceSchedulerService> _logger;
    private readonly RebalanceSchedulerOptions _options;

    // Track the last drift check timestamp per portfolio to enforce MinTriggerDays
    private readonly Dictionary<Guid, DateTimeOffset> _lastDriftAlert = new();

    public RebalanceSchedulerService(
        IServiceScopeFactory scopeFactory,
        IOptions<RebalanceSchedulerOptions> options,
        ILogger<RebalanceSchedulerService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RebalanceSchedulerService started. Check interval: {Interval}s", _options.CheckIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessScheduledRebalancesAsync(stoppingToken);
                await ProcessThresholdDriftAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during scheduled rebalance processing");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.CheckIntervalSeconds), stoppingToken);
        }

        _logger.LogInformation("RebalanceSchedulerService stopped");
    }

    /// <summary>
    /// Checks all enabled rebalance schedules and creates rebalance runs
    /// for schedules that are due (next_run_at <= now).
    /// </summary>
    private async Task ProcessScheduledRebalancesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        var schedules = await repository.GetRebalanceSchedulesAsync(
            new RebalanceScheduleQuery(
                PortfolioId: null,
                AllocationPlanId: null,
                IsEnabled: true,
                Page: 1,
                PageSize: _options.MaxSchedulesPerCycle), ct);

        foreach (var schedule in schedules)
        {
            try
            {
                if (schedule.NextRunAt is null || schedule.NextRunAt > DateTimeOffset.UtcNow)
                    continue;

                _logger.LogInformation(
                    "Scheduled rebalance triggered: Schedule={ScheduleName} ({ScheduleId}), Portfolio={PortfolioId}",
                    schedule.Name, schedule.ScheduleId, schedule.PortfolioId);

                // Create a rebalance run for this schedule
                var run = await repository.CreateRebalanceRunAsync(
                    new CreateRebalanceRunRequest(
                        PortfolioId: schedule.PortfolioId,
                        AllocationPlanId: schedule.AllocationPlanId,
                        TriggerType: RebalanceTriggerType.Scheduled,
                        Notes: $"Auto-triggered by schedule: {schedule.Name}"),
                    actor: "system", ct);

                // Run the analysis immediately
                var engine = scope.ServiceProvider.GetRequiredService<RebalancingEngine>();
                await engine.AnalyzePortfolioAsync(run.RunId, "system", ct);

                // Update schedule's last run timestamp
                await repository.UpdateRebalanceScheduleAsync(schedule.ScheduleId,
                    new UpdateRebalanceScheduleRequest(
                        Name: null,
                        CronExpression: null,
                        IsEnabled: null,
                        Notes: null), ct);

                _logger.LogInformation(
                    "Scheduled rebalance completed: RunId={RunId}, Schedule={ScheduleName}",
                    run.RunId, schedule.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to process scheduled rebalance: ScheduleId={ScheduleId}, Portfolio={PortfolioId}",
                    schedule.ScheduleId, schedule.PortfolioId);
            }
        }
    }

    /// <summary>
    /// Checks all enabled rebalance thresholds against current portfolio allocations.
    /// Creates rebalance runs when drift exceeds the configured thresholds.
    /// </summary>
    private async Task ProcessThresholdDriftAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        var thresholds = await repository.GetRebalanceThresholdsAsync(
            new RebalanceThresholdQuery(
                PortfolioId: null,
                AllocationTargetId: null,
                IsEnabled: true,
                Page: 1,
                PageSize: _options.MaxThresholdsPerCycle), ct);

        // Group thresholds by portfolio for efficient processing
        var portfolioGroups = thresholds
            .GroupBy(t => t.PortfolioId)
            .ToList();

        foreach (var portfolioGroup in portfolioGroups)
        {
            var portfolioId = portfolioGroup.Key;

            try
            {
                // Check MinTriggerDays enforcement
                if (_lastDriftAlert.TryGetValue(portfolioId, out var lastAlert))
                {
                    var minDays = portfolioGroup.Min(t => t.MinTriggerDays) ?? _options.DefaultMinTriggerDays;
                    if (DateTimeOffset.UtcNow - lastAlert < TimeSpan.FromDays(minDays))
                        continue;
                }

                // If thresholds are not tied to a specific allocation target,
                // we need to find the active plan. For simplicity, we check
                // for any threshold with AllocationTargetId == null that covers
                // the whole portfolio.
                var portfolioThresholds = portfolioGroup.ToList();
                var hasPortfolioWideThreshold = portfolioThresholds.Any(t => t.AllocationTargetId is null);

                if (!hasPortfolioWideThreshold)
                {
                    // Each threshold is target-specific, so we need to get the allocation plans
                    // This is a more complex check - for now, we skip portfolio-wide check
                    // and let individual threshold-target checks happen elsewhere
                    continue;
                }

                // Use the rebalancing engine to check drift
                var engine = scope.ServiceProvider.GetRequiredService<RebalancingEngine>();

                // Find the active allocation plan for this portfolio
                var plans = await repository.GetAllocationPlansAsync(
                    new AllocationPlanQuery(
                        PortfolioId: portfolioId,
                        Status: AllocationPlanStatus.Active,
                        IncludeTargets: false,
                        Page: 1,
                        PageSize: 10), ct);
                var activePlan = plans.FirstOrDefault();
                if (activePlan is null)
                    continue;

                var drifted = await engine.CheckThresholdDriftAsync(
                    portfolioId, activePlan.PlanId, ct);

                if (drifted)
                {
                    _logger.LogWarning(
                        "Portfolio drift detected: PortfolioId={PortfolioId}, creating rebalance run",
                        portfolioId);

                    // Create a rebalance run triggered by threshold drift
                    var run = await repository.CreateRebalanceRunAsync(
                        new CreateRebalanceRunRequest(
                            PortfolioId: portfolioId,
                            AllocationPlanId: activePlan.PlanId,
                            TriggerType: RebalanceTriggerType.ThresholdDrift,
                            Notes: $"Auto-triggered by threshold drift detection"),
                        actor: "system", ct);

                    // Run analysis
                    await engine.AnalyzePortfolioAsync(run.RunId, "system", ct);

                    // Track the alert time to enforce MinTriggerDays
                    _lastDriftAlert[portfolioId] = DateTimeOffset.UtcNow;

                    _logger.LogInformation(
                        "Threshold drift rebalance created: RunId={RunId}, PortfolioId={PortfolioId}",
                        run.RunId, portfolioId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to check threshold drift for portfolio: PortfolioId={PortfolioId}",
                    portfolioId);
            }
        }
    }
}

/// <summary>
/// Configuration options for the RebalanceSchedulerService.
/// </summary>
public sealed record RebalanceSchedulerOptions
{
    public const string SectionName = "RebalanceScheduler";

    /// <summary>
    /// Interval in seconds between background checks. Default: 300 (5 minutes).
    /// </summary>
    public int CheckIntervalSeconds { get; set; } = 300;

    /// <summary>
    /// Maximum number of schedules to process per cycle. Default: 50.
    /// </summary>
    public int MaxSchedulesPerCycle { get; set; } = 50;

    /// <summary>
    /// Maximum number of thresholds to evaluate per cycle. Default: 100.
    /// </summary>
    public int MaxThresholdsPerCycle { get; set; } = 100;

    /// <summary>
    /// Default minimum days between auto-triggered rebalances. Default: 7.
    /// </summary>
    public int DefaultMinTriggerDays { get; set; } = 7;
}
