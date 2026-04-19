using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_voting_meetings", Schema = "fund_balance")]
public class InvestorVotingMeeting
{
    [Key]
    [Column("meeting_id")]
    public Guid MeetingId { get; set; }

    [Required]
    [Column("fund_id")]
    [MaxLength(100)]
    public string FundId { get; set; } = string.Empty;

    [Required]
    [Column("title")]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Required]
    [Column("meeting_type")]
    [MaxLength(30)]
    public string MeetingType { get; set; } = string.Empty;

    [Required]
    [Column("meeting_date_utc")]
    public DateTime MeetingDateUtc { get; set; }

    [Required]
    [Column("duration_minutes")]
    public int DurationMinutes { get; set; } = 60;

    [Column("location_details")]
    public string? LocationDetails { get; set; }

    [Column("virtual_meeting_link")]
    public string? VirtualMeetingLink { get; set; }

    [Required]
    [Column("organizer_id")]
    public Guid OrganizerId { get; set; }

    [Required]
    [Column("created_at_utc")]
    public DateTime CreatedAtUtc { get; set; }

    [Required]
    [Column("status")]
    [MaxLength(30)]
    public string Status { get; set; } = "SCHEDULED";

    [Column("total_invited")]
    public int? TotalInvited { get; set; }

    [Column("total_attended")]
    public int? TotalAttended { get; set; }

    // Navigation properties
    public virtual ICollection<InvestorMeetingAttendance> Attendances { get; set; } = new List<InvestorMeetingAttendance>();
    public virtual ICollection<MeetingProposal> MeetingProposals { get; set; } = new List<MeetingProposal>();
}