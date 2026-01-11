namespace InvestorProfileService.Investors;

/// <summary>
/// Bank account status
/// </summary>
public enum BankAccountStatus
{
    /// <summary>
    /// Pending verification
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Active and can be used for transactions
    /// </summary>
    Active = 1,

    /// <summary>
    /// Verification failed
    /// </summary>
    Failed = 2,

    /// <summary>
    /// Account is inactive
    /// </summary>
    Inactive = 3
}
