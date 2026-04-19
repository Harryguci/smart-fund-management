using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_voting_options", Schema = "fund_balance")]
public class InvestorVotingOption
{
    [Key]
    [Column("option_id")]
    public Guid OptionId { get; set; }

    [Required]
    [Column("proposal_id")]
    public Guid ProposalId { get; set; }

    [Required]
    [Column("option_value")]
    [MaxLength(50)]
    public string OptionValue { get; set; } = string.Empty;

    [Required]
    [Column("display_label")]
    [MaxLength(100)]
    public string DisplayLabel { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Required]
    [Column("sort_order")]
    public int SortOrder { get; set; }

    // Navigation properties
    [ForeignKey("ProposalId")]
    public virtual InvestorVotingProposal Proposal { get; set; } = null!;
    
    public virtual ICollection<InvestorVote> Votes { get; set; } = new List<InvestorVote>();
}