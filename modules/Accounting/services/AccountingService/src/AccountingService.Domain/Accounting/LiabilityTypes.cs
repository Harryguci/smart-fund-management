namespace AccountingService.Domain.Accounting;

/// <summary>Standard liability categories used in NAV and reports.</summary>
public static class LiabilityTypes
{
    public const string ManagementFee = "ManagementFee";
    public const string CustodianFee = "CustodianFee";
    public const string AdminFee = "AdminFee";
    public const string AuditorFee = "AuditorFee";
    public const string PerformanceFee = "PerformanceFee";
    public const string RedemptionPayable = "RedemptionPayable";
    public const string Tax = "Tax";
    public const string Other = "Other";

    public static readonly string[] All =
    [
        ManagementFee,
        CustodianFee,
        AdminFee,
        AuditorFee,
        PerformanceFee,
        RedemptionPayable,
        Tax,
        Other
    ];

    public static string DisplayName(string liabilityType) => liabilityType switch
    {
        ManagementFee => "Management fee payable",
        CustodianFee => "Custodian fee payable",
        AdminFee => "Fund administration fee payable",
        AuditorFee => "Auditor fees payable",
        PerformanceFee => "Performance fee payable (provisional)",
        RedemptionPayable => "Redemptions payable (T+3 pending)",
        Tax => "Tax provision",
        Other => "Other payables",
        _ => liabilityType
    };
}
