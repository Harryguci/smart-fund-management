using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("certificate_requests", Schema = "fund_balance")]
public class CertificateRequest
{
    [Key]
    [Column("request_id")]
    public Guid RequestId { get; set; }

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

    [Required]
    [Column("status")]
    [MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    [Required]
    [Column("submitted_by")]
    public Guid SubmittedBy { get; set; }

    [Column("reviewed_by")]
    public Guid? ReviewedBy { get; set; }

    [Column("executed_movement_id")]
    public Guid? ExecutedMovementId { get; set; }

    [Column("note")]
    [MaxLength(1000)]
    public string? Note { get; set; }

    [Column("reference_id")]
    [MaxLength(200)]
    public string? ReferenceId { get; set; }

    [Required]
    [Column("idempotency_key")]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    [Required]
    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; }

    [Column("reviewed_at_utc")]
    public DateTime? ReviewedAtUtc { get; set; }

    [Column("executed_at_utc")]
    public DateTime? ExecutedAtUtc { get; set; }
}