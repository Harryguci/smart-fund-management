using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_wallet_credits", Schema = "fund_balance")]
public class InvestorWalletCredit
{
    [Key]
    [Column("transaction_id")]
    public Guid TransactionId { get; set; }

    [Required]
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("amount")]
    public decimal Amount { get; set; }

    [Required]
    [Column("currency")]
    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    [Required]
    [Column("provider")]
    [MaxLength(50)]
    public string Provider { get; set; } = string.Empty;

    [Required]
    [Column("method")]
    [MaxLength(50)]
    public string Method { get; set; } = string.Empty;

    [Required]
    [Column("occurred_at_utc")]
    public DateTime OccurredAtUtc { get; set; }

    [Required]
    [Column("credited_at_utc")]
    public DateTime CreditedAtUtc { get; set; }
}