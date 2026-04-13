namespace FundBalanceService.Api.Options;

public sealed class CertificateLedgerOptions
{
    public const string SectionName = "CertificateLedger";

    /// <summary>When false, investor POST issuance/redemption is disabled; use certificate requests + admin approval.</summary>
    public bool AllowInvestorDirectIssuanceRedemption { get; set; }

    /// <summary>When true, approving an issuance request requires wallet balance &gt;= request amount (same currency).</summary>
    public bool RequireWalletBalanceOnIssuanceApprove { get; set; } = true;
}
