using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_wallet_balances", Schema = "fund_balance")]
public class InvestorWalletBalance
{
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("currency")]
    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    [Required]
    [Column("balance")]
    public decimal Balance { get; set; } = 0m;

    [Required]
    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; }

    // Composite primary key
    public override bool Equals(object? obj)
    {
        return obj is InvestorWalletBalance other &&
               InvestorId == other.InvestorId &&
               Currency == other.Currency;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(InvestorId, Currency);
    }
}