using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("fund_flows", Schema = "fund_balance")]
public class FundFlow
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Required]
    [Column("fund_id")]
    [MaxLength(50)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("fund_name")]
    [MaxLength(255)]
    public string FundName { get; set; } = string.Empty;

    [Required]
    [Column("type")]
    [MaxLength(50)]
    public string Type { get; set; } = string.Empty;

    [Required]
    [Column("amount")]
    public decimal Amount { get; set; }

    [Required]
    [Column("currency")]
    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    [Column("investor_name")]
    [MaxLength(255)]
    public string? InvestorName { get; set; }

    [Column("channel")]
    [MaxLength(100)]
    public string? Channel { get; set; }

    [Required]
    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}