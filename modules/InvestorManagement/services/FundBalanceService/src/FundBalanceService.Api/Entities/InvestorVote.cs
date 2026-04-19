using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_votes", Schema = "fund_balance")]
public class InvestorVote
{
    [Key]
    [Column("vote_id")]
    public Guid VoteId { get; set; }

    [Required]
    [Column("proposal_id")]
    public Guid ProposalId { get; set; }

    [Required]
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("option_id")]
    public Guid OptionId { get; set; }

    [Required]
    [Column("vote_value")]
    [MaxLength(50)]
    public string VoteValue { get; set; } = string.Empty;

    [Required]
    [Column("vote_weight")]
    public decimal VoteWeight { get; set; } = 1.000000m;

    [Column("vote_reason")]
    public string? VoteReason { get; set; }

    [Required]
    [Column("submitted_at_utc")]
    public DateTime SubmittedAtUtc { get; set; }

    [Column("ip_address")]
    public string? IpAddress { get; set; }

    [Column("user_agent")]
    public string? UserAgent { get; set; }

    [Required]
    [Column("idempotency_key")]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    // Navigation properties
    [ForeignKey("ProposalId")]
    public virtual InvestorVotingProposal Proposal { get; set; } = null!;
    
    [ForeignKey("OptionId")]
    public virtual InvestorVotingOption Option { get; set; } = null!;
}