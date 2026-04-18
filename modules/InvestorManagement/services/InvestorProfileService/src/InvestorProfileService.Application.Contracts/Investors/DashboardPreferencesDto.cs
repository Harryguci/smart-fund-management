using System;

namespace InvestorProfileService.Investors;

public class DashboardPreferencesDto
{
    public Guid Id { get; set; }

    public Guid InvestorId { get; set; }

    public string WatchlistSymbols { get; set; } = "[]";

    public string WidgetLayout { get; set; } = "{}";

    public string SelectedBenchmarks { get; set; } = "[]";

    public string RefreshMode { get; set; } = "polling";

    public string DefaultSymbols { get; set; } = "[\"AAPL\",\"IVV\",\"MSFT\"]";
}
