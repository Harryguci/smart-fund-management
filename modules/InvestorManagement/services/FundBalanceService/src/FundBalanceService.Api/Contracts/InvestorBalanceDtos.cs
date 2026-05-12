namespace FundBalanceService.Api.Contracts;

public sealed class InvestorWalletBalanceItemDto
{
    public string Currency { get; set; } = "VND";
    public decimal Balance { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class InvestorWalletSummaryDto
{
    public Guid InvestorId { get; set; }
    public decimal TotalBalance { get; set; }
    public decimal TotalCredited { get; set; }
    public DateTime? LastTransactionAtUtc { get; set; }
    public IReadOnlyList<InvestorWalletBalanceItemDto> Balances { get; set; } = [];
}

public sealed class InvestorWalletTransactionDto
{
    public Guid TransactionId { get; set; }
    public Guid InvestorId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string Provider { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? ReferenceId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime CreditedAtUtc { get; set; }
}

public sealed class InvestorWalletTransactionsQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Currency { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public enum WalletAdjustmentDirection
{
    Credit = 1,
    Debit = 2
}

public sealed class InvestorWalletAdjustmentRequestDto
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public WalletAdjustmentDirection Direction { get; set; } = WalletAdjustmentDirection.Credit;
    public string Reason { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class InvestorWalletAdjustmentResponseDto
{
    public InvestorWalletSummaryDto Summary { get; set; } = new();
    public InvestorWalletTransactionDto Transaction { get; set; } = new();
}

public sealed class InvestorWalletTransactionsResponseDto
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public IReadOnlyList<InvestorWalletTransactionDto> Items { get; set; } = [];
}

public enum CertificateMovementType
{
    Issuance = 1,
    Redemption = 2
}

public sealed class InvestorCertificatePositionDto
{
    public Guid InvestorId { get; set; }
    public string FundId { get; set; } = "default-fund";
    public decimal UnitsBalance { get; set; }

    /// <summary>Sum of certificate units across all investors for this fund.</summary>
    public decimal TotalFundUnitsOutstanding { get; set; }

    /// <summary>Share of fund units held by this investor, percent 0–100.</summary>
    public decimal OwnershipPercentage { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class InvestorCertificateMovementDto
{
    public Guid MovementId { get; set; }
    public Guid InvestorId { get; set; }
    public string FundId { get; set; } = "default-fund";
    public CertificateMovementType Type { get; set; }
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? ReferenceId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class InvestorCertificateIssueRedeemRequest
{
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? ReferenceId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? FundId { get; set; }
}

/// <summary>Investor-submitted certificate request (pending admin/specialist approval).</summary>
public sealed class InvestorCertificateRequestSubmitDto
{
    public CertificateMovementType Type { get; set; }
    public string FundId { get; set; } = "default-fund";
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? ReferenceId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? Note { get; set; }
}

public sealed class FundCapTableQuery
{
    public string FundId { get; set; } = "default-fund";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class FundCapTableEntryDto
{
    public Guid InvestorId { get; set; }
    public decimal UnitsBalance { get; set; }
    public decimal TotalFundUnitsOutstanding { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class FundCapTableResponseDto
{
    public string FundId { get; set; } = "default-fund";
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public IReadOnlyList<FundCapTableEntryDto> Items { get; set; } = [];
}

public sealed class CertificateLedgerReconciliationRowDto
{
    public string FundId { get; set; } = "";
    public decimal PositionsSumUnits { get; set; }
    public decimal MovementsNetUnits { get; set; }
    public bool IsConsistent { get; set; }
}

public enum CertificateRequestStatus
{
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Executed = 4
}

public sealed class AdminCertificateRequestCreateDto
{
    public Guid InvestorId { get; set; }
    public string FundId { get; set; } = "default-fund";
    public CertificateMovementType Type { get; set; }
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? Note { get; set; }
    public string? ReferenceId { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class AdminCertificateRequestDto
{
    public Guid RequestId { get; set; }
    public Guid InvestorId { get; set; }
    public string FundId { get; set; } = "default-fund";
    public CertificateMovementType Type { get; set; }
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public CertificateRequestStatus Status { get; set; }
    public Guid SubmittedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    public Guid? ExecutedMovementId { get; set; }
    public string? Note { get; set; }
    public string? ReferenceId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }
}

public sealed class AdminCertificateRequestsQuery
{
    public CertificateRequestStatus? Status { get; set; }
    public Guid? InvestorId { get; set; }
    public string? FundId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class AdminCertificateRequestDecisionDto
{
    public string? Note { get; set; }
}
