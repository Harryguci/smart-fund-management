using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundBalanceService.Api.Entities;

[Table("investor_meeting_attendance", Schema = "fund_balance")]
public class InvestorMeetingAttendance
{
    [Key]
    [Column("attendance_id")]
    public Guid AttendanceId { get; set; }

    [Required]
    [Column("meeting_id")]
    public Guid MeetingId { get; set; }

    [Required]
    [Column("investor_id")]
    public Guid InvestorId { get; set; }

    [Required]
    [Column("attendance_status")]
    [MaxLength(30)]
    public string AttendanceStatus { get; set; } = string.Empty;

    [Column("confirmed_at_utc")]
    public DateTime? ConfirmedAtUtc { get; set; }

    [Column("attended_at_utc")]
    public DateTime? AttendedAtUtc { get; set; }

    [Column("check_in_method")]
    [MaxLength(30)]
    public string? CheckInMethod { get; set; }

    [Column("proxy_investor_id")]
    public Guid? ProxyInvestorId { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    // Navigation properties
    [ForeignKey("MeetingId")]
    public virtual InvestorVotingMeeting Meeting { get; set; } = null!;
}