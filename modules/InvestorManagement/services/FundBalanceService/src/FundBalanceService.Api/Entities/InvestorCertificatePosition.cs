using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_certificate_positions", Schema = "fund_balance")]
public class InvestorCertificatePosition
{
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("fund_id")]
    [MaxLength(100)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("units_balance")]
    public decimal UnitsBalance { get; set; } = 0.000000m;

    [Required]
    [Column("updated_at_utc")]
    public DateTime UpdatedAtUtc { get; set; }

    // Composite primary key
    public override bool Equals(object? obj)
    {
        return obj is InvestorCertificatePosition other &&
               InvestorId == other.InvestorId &&
               FundId == other.FundId;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(InvestorId, FundId);
    }
}