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
