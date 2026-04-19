using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("certificate_movements", Schema = "fund_balance")]
public class CertificateMovement
{
    [Key]
    [Column("movement_id")]
    public Guid MovementId { get; set; }

    [Required]
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("fund_id")]
    [MaxLength(100)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("type")]
    [MaxLength(30)]
    public string Type { get; set; } = string.Empty;

    [Required]
    [Column("units")]
    public decimal Units { get; set; }

    [Required]
    [Column("amount")]
    public decimal Amount { get; set; }

    [Required]
    [Column("currency")]
    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    [Column("reference_id")]
    [MaxLength(200)]
    public string? ReferenceId { get; set; }

    [Required]
    [Column("idempotency_key")]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    [Required]
    [Column("occurred_at_utc")]
    public DateTime OccurredAtUtc { get; set; }
}