namespace InvestorProfileService.Investors;

public class UpdateDashboardPreferencesDto
{
    public string? WatchlistSymbols { get; set; }

    public string? WidgetLayout { get; set; }

    public string? SelectedBenchmarks { get; set; }

    public string? RefreshMode { get; set; }

    public string? DefaultSymbols { get; set; }
}
