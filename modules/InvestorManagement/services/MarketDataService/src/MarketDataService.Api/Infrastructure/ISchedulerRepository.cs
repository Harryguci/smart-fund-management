namespace MarketDataService.Api.Infrastructure;

public interface ISchedulerRepository
{
    Task<SchedulerSettings> GetSettingsAsync(CancellationToken ct);
    Task UpdateSettingsAsync(SchedulerSettings settings, CancellationToken ct);
}
