using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_voting_eligibility", Schema = "fund_balance")]
public class InvestorVotingEligibility
{
    [Key]
    [Column("eligibility_id")]
    public Guid EligibilityId { get; set; }

    [Required]
    [Column("proposal_id")]
    public Guid ProposalId { get; set; }

    [Required]
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("is_eligible")]
    public bool IsEligible { get; set; } = true;

    [Column("eligibility_reason")]
    public string? EligibilityReason { get; set; }

    [Required]
    [Column("certificate_units")]
    public decimal CertificateUnits { get; set; } = 0.000000m;

    [Required]
    [Column("vote_weight")]
    public decimal VoteWeight { get; set; } = 1.000000m;

    [Required]
    [Column("snapshot_taken_utc")]
    public DateTime SnapshotTakenUtc { get; set; }

    // Navigation properties
    [ForeignKey("ProposalId")]
    public virtual InvestorVotingProposal Proposal { get; set; } = null!;
}