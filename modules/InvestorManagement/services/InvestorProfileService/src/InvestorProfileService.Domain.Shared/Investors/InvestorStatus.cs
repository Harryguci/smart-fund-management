namespace InvestorProfileService.Investors;

/// <summary>
/// Investor account status
/// </summary>
public enum InvestorStatus
{
    /// <summary>
    /// Account is pending verification
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Account is active and can perform transactions
    /// </summary>
    Active = 1,

    /// <summary>
    /// Account is temporarily suspended
    /// </summary>
    Suspended = 2,

    /// <summary>
    /// Account is deactivated
    /// </summary>
    Inactive = 3,

    /// <summary>
    /// Account requires KYC verification
    /// </summary>
    RequiresKyc = 4,

    /// <summary>
    /// Account has failed compliance checks
    /// </summary>
    ComplianceReview = 5,

    /// <summary>
    /// Account has been rejected
    /// </summary>
    Rejected = 6
}
