namespace FundBalanceService.Api;

public static class CertificateOwnershipMath
{
    /// <summary>Returns ownership percentage in range [0, 100] with up to 6 decimal places.</summary>
    public static decimal ComputeOwnershipPercentage(decimal investorUnits, decimal totalFundUnits)
    {
        if (totalFundUnits <= 0m || investorUnits <= 0m)
        {
            return 0m;
        }

        return Math.Round(investorUnits / totalFundUnits * 100m, 6, MidpointRounding.AwayFromZero);
    }
}
