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
