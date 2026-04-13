using FundBalanceService.Api;
using Xunit;

namespace FundBalanceService.Api.Tests;

public sealed class CertificateOwnershipMathTests
{
    [Theory]
    [InlineData(25, 100, 25)]
    [InlineData(0, 100, 0)]
    [InlineData(10, 0, 0)]
    [InlineData(100, 100, 100)]
    public void ComputeOwnershipPercentage_matches_expected(decimal investorUnits, decimal totalFund, decimal expected)
    {
        var pct = CertificateOwnershipMath.ComputeOwnershipPercentage(investorUnits, totalFund);
        Assert.Equal(expected, pct);
    }

    [Fact]
    public void ComputeOwnershipPercentage_one_third_rounds_to_six_decimals()
    {
        var pct = CertificateOwnershipMath.ComputeOwnershipPercentage(1, 3);
        Assert.Equal(33.333333m, pct);
    }
}
