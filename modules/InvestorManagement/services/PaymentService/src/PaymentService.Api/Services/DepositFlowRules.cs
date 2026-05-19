using PaymentService.Api.Models;
using PaymentService.Api.Models.Enums;

namespace PaymentService.Api.Services;

public static class DepositFlowRules
{
    public const string PaidAwaitingSpecialistReview = "PaidAwaitingSpecialistReview";

    public static bool IsVietQrFlow(PaymentTransaction transaction) =>
        string.Equals(transaction.DepositFlow, "vietqr", StringComparison.OrdinalIgnoreCase);

    public static bool IsCheckoutFlow(PaymentTransaction transaction) =>
        string.Equals(transaction.DepositFlow, "checkout", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// PayOS reported payment success but wallet credit must wait for specialist approval.
    /// </summary>
    public static bool ShouldDeferWalletCreditOnProviderPaid(PaymentTransaction transaction) =>
        transaction.Provider == PaymentProviderType.PayOS && IsVietQrFlow(transaction);

    public static bool ShouldPublishWalletCredit(PaymentTransaction transaction, PaymentStatus appliedStatus) =>
        appliedStatus == PaymentStatus.Completed;
}
