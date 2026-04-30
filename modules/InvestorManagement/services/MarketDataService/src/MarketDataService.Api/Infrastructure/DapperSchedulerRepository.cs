using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperSchedulerRepository : ISchedulerRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperSchedulerRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<SchedulerSettings> GetSettingsAsync(CancellationToken ct)
    {
        const string sql = """
            select polling_interval_seconds as PollingIntervalSeconds,
                   start_time_utc as StartTimeUtc,
                   end_time_utc as EndTimeUtc,
                   ignored_dates as IgnoredDates,
                   ignored_days_of_week as IgnoredDaysOfWeek,
                   updated_at as UpdatedAt
            from market_data.scheduler_settings
            where id = 1
            """;

        await using var connection = _connectionFactory();
        var settings = await connection.QuerySingleOrDefaultAsync<SchedulerSettings>(new CommandDefinition(sql, cancellationToken: ct));
        return settings ?? new SchedulerSettings();
    }

    public async Task UpdateSettingsAsync(SchedulerSettings settings, CancellationToken ct)
    {
        const string sql = """
            update market_data.scheduler_settings
            set polling_interval_seconds = @PollingIntervalSeconds,
                start_time_utc = @StartTimeUtc,
                end_time_utc = @EndTimeUtc,
                ignored_dates = @IgnoredDates,
                ignored_days_of_week = @IgnoredDaysOfWeek,
                updated_at = now()
            where id = 1
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(sql, settings, cancellationToken: ct));
    }
}
