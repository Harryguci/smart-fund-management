using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("meeting_proposals", Schema = "fund_balance")]
public class MeetingProposal
{
    [Column("meeting_id")]
    public Guid MeetingId { get; set; }

    [Column("proposal_id")]
    public Guid ProposalId { get; set; }

    [Required]
    [Column("agenda_item_number")]
    public int AgendaItemNumber { get; set; } = 0;

    [Column("discussion_minutes")]
    public int? DiscussionMinutes { get; set; }

    // Navigation properties
    [ForeignKey("MeetingId")]
    public virtual InvestorVotingMeeting Meeting { get; set; } = null!;
    
    [ForeignKey("ProposalId")]
    public virtual InvestorVotingProposal Proposal { get; set; } = null!;
}