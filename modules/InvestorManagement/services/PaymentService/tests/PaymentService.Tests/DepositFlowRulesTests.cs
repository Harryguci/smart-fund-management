using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Services;

namespace PaymentService.Tests;

public class DepositFlowRulesTests
{
    [Theory]
    [InlineData("vietqr", true)]
    [InlineData("VietQR", true)]
    [InlineData("checkout", false)]
    [InlineData("offline", false)]
    [InlineData(null, false)]
    public void ShouldDeferWalletCreditOnProviderPaid_OnlyForPayOsVietQr(string? flow, bool expected)
    {
        var transaction = new PaymentTransaction
        {
            Provider = PaymentProviderType.PayOS,
            DepositFlow = flow
        };

        Assert.Equal(expected, DepositFlowRules.ShouldDeferWalletCreditOnProviderPaid(transaction));
    }

    [Fact]
    public void ShouldDeferWalletCreditOnProviderPaid_FalseForManualBankTransfer()
    {
        var transaction = new PaymentTransaction
        {
            Provider = PaymentProviderType.ManualBankTransfer,
            DepositFlow = "vietqr"
        };

        Assert.False(DepositFlowRules.ShouldDeferWalletCreditOnProviderPaid(transaction));
    }

    [Fact]
    public void ShouldPublishWalletCredit_OnlyWhenCompleted()
    {
        var transaction = new PaymentTransaction();
        Assert.True(DepositFlowRules.ShouldPublishWalletCredit(transaction, PaymentStatus.Completed));
        Assert.False(DepositFlowRules.ShouldPublishWalletCredit(transaction, PaymentStatus.Processing));
    }
}
