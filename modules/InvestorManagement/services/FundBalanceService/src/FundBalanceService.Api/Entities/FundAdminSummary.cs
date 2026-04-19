using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("fund_admin_summaries", Schema = "fund_balance")]
public class FundAdminSummary
{
    [Key]
    [Column("fund_id")]
    [MaxLength(50)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("name")]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Column("currency")]
    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    [Required]
    [Column("nav")]
    public decimal Nav { get; set; }

    [Column("nav_date")]
    public DateOnly? NavDate { get; set; }

    [Required]
    [Column("aum")]
    public decimal Aum { get; set; }

    [Required]
    [Column("aum_change_1d")]
    public decimal AumChange1d { get; set; } = 0m;

    [Required]
    [Column("cash_pct")]
    public decimal CashPercentage { get; set; } = 0m;

    [Required]
    [Column("investor_count")]
    public int InvestorCount { get; set; } = 0;

    [Required]
    [Column("status")]
    [MaxLength(50)]
    public string Status { get; set; } = "Active";

    [Required]
    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;

    [Required]
    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; }

    [Column("created_by")]
    public Guid? CreatedBy { get; set; }

    [Column("updated_at_utc")]
    public DateTime? UpdatedAtUtc { get; set; }

    [Column("updated_by")]
    public Guid? UpdatedBy { get; set; }

    [Column("deleted_at_utc")]
    public DateTime? DeletedAtUtc { get; set; }

    [Column("deleted_by")]
    public Guid? DeletedBy { get; set; }
}