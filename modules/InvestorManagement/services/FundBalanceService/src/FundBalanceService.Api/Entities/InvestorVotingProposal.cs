using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Entities;

[Table("investor_voting_proposals", Schema = "fund_balance")]
public class InvestorVotingProposal
{
    [Key]
    [Column("proposal_id")]
    public Guid ProposalId { get; set; }

    [Required]
    [Column("fund_id")]
    [MaxLength(100)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("title")]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Column("description")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Column("proposal_type")]
    [MaxLength(50)]
    public string ProposalType { get; set; } = string.Empty;

    [Required]
    [Column("voting_method")]
    [MaxLength(30)]
    public string VotingMethod { get; set; } = string.Empty;

    [Required]
    [Column("voting_threshold_percent")]
    public decimal VotingThresholdPercent { get; set; } = 50.00m;

    [Required]
    [Column("quorum_percent")]
    public decimal QuorumPercent { get; set; } = 50.00m;

    [Required]
    [Column("created_by")]
    public Guid CreatedBy { get; set; }

    [Required]
    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; }

    [Required]
    [Column("voting_start_utc")]
    public DateTime VotingStartUtc { get; set; }

    [Required]
    [Column("voting_end_utc")]
    public DateTime VotingEndUtc { get; set; }

    [Required]
    [Column("status")]
    [MaxLength(30)]
    public string Status { get; set; } = "DRAFT";

    [Column("total_eligible_votes")]
    public decimal? TotalEligibleVotes { get; set; }

    [Column("total_votes_cast")]
    public decimal? TotalVotesCast { get; set; }

    [Column("votes_for")]
    public decimal? VotesFor { get; set; }

    [Column("votes_against")]
    public decimal? VotesAgainst { get; set; }

    [Column("votes_abstain")]
    public decimal? VotesAbstain { get; set; }

    [Column("result_calculated_at_utc")]
    public DateTime? ResultCalculatedAtUtc { get; set; }

    [Column("decision_notes")]
    public string? DecisionNotes { get; set; }

    // Navigation properties
    public virtual ICollection<InvestorVotingOption> VotingOptions { get; set; } = new List<InvestorVotingOption>();
    public virtual ICollection<InvestorVote> Votes { get; set; } = new List<InvestorVote>();
    public virtual ICollection<InvestorVotingEligibility> VotingEligibility { get; set; } = new List<InvestorVotingEligibility>();
    public virtual ICollection<MeetingProposal> MeetingProposals { get; set; } = new List<MeetingProposal>();
}