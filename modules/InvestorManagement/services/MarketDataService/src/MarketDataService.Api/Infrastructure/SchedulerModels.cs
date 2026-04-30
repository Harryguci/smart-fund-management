namespace MarketDataService.Api.Infrastructure;

public sealed class SchedulerSettings
{
    public int PollingIntervalSeconds { get; set; } = 60;
    public TimeSpan StartTimeUtc { get; set; } = TimeSpan.Zero;
    public TimeSpan EndTimeUtc { get; set; } = new TimeSpan(23, 59, 59);
    public DateTime[]? IgnoredDates { get; set; }
    public int[]? IgnoredDaysOfWeek { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class UpdateSchedulerSettingsRequest
{
    public int? PollingIntervalSeconds { get; set; }
    public string? StartTimeUtc { get; set; } // Format: "HH:mm:ss"
    public string? EndTimeUtc { get; set; }   // Format: "HH:mm:ss"
    public DateTime[]? IgnoredDates { get; set; }
    public int[]? IgnoredDaysOfWeek { get; set; }
}

public sealed class SchedulerSettingsDto
{
    public int PollingIntervalSeconds { get; set; }
    public string StartTimeUtc { get; set; } = null!;
    public string EndTimeUtc { get; set; } = null!;
    public DateTime[] IgnoredDates { get; set; } = Array.Empty<DateTime>();
    public int[] IgnoredDaysOfWeek { get; set; } = Array.Empty<int>();
    public DateTimeOffset UpdatedAt { get; set; }
}
