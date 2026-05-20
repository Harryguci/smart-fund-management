using System;

namespace AccountingService.Application.Contracts.Accounting;

/// <summary>
/// How liabilities are aggregated for NAV.
/// OutstandingAsOfDate (default): sum all unpaid rows with AccruedDate before end of trading date.
/// SameDayOnly: legacy behavior — only rows accrued on the trading date.
/// </summary>
public class LiabilityAccrualOptions
{
    public const string SectionName = "LiabilityAccrual";

    public string Mode { get; set; } = "OutstandingAsOfDate";

    public bool UseOutstandingAsOfDate =>
        string.Equals(Mode, "OutstandingAsOfDate", StringComparison.OrdinalIgnoreCase);
}
