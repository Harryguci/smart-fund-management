using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace InvestorProfileService.Dashboard;

public class DashboardPreferences : FullAuditedAggregateRoot<Guid>
{
    public Guid InvestorId { get; private set; }
    public string WatchlistSymbols { get; private set; }
    public string WidgetLayout { get; private set; }
    public string SelectedBenchmarks { get; private set; }
    public string RefreshMode { get; private set; }
    public string DefaultSymbols { get; private set; }

    private DashboardPreferences()
    {
        WatchlistSymbols = "[]";
        WidgetLayout = "{}";
        SelectedBenchmarks = "[]";
        RefreshMode = "polling";
        DefaultSymbols = "[\"AAPL\",\"IVV\",\"MSFT\"]";
    }

    public DashboardPreferences(Guid id, Guid investorId) : base(id)
    {
        if (investorId == Guid.Empty)
        {
            throw new BusinessException("InvestorProfileService:InvalidInvestorId");
        }

        InvestorId = investorId;
        WatchlistSymbols = "[]";
        WidgetLayout = "{}";
        SelectedBenchmarks = "[]";
        RefreshMode = "polling";
        DefaultSymbols = "[\"AAPL\",\"IVV\",\"MSFT\"]";
    }

    public void Update(
        string watchlistSymbols,
        string widgetLayout,
        string selectedBenchmarks,
        string refreshMode,
        string defaultSymbols)
    {
        WatchlistSymbols = Check.NotNullOrWhiteSpace(watchlistSymbols, nameof(watchlistSymbols), 2000);
        WidgetLayout = Check.NotNullOrWhiteSpace(widgetLayout, nameof(widgetLayout), 4000);
        SelectedBenchmarks = Check.NotNullOrWhiteSpace(selectedBenchmarks, nameof(selectedBenchmarks), 2000);
        RefreshMode = Check.NotNullOrWhiteSpace(refreshMode, nameof(refreshMode), 20);
        DefaultSymbols = Check.NotNullOrWhiteSpace(defaultSymbols, nameof(defaultSymbols), 2000);
    }
}
