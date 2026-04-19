using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Contracts;

#region Voting Proposal DTOs

public sealed record VotingProposalCreateDto
{
    [JsonPropertyName("fundId")]
    public required string FundId { get; init; }
    
    [JsonPropertyName("title")]
    public required string Title { get; init; }
    
    [JsonPropertyName("description")]
    public required string Description { get; init; }
    
    [JsonPropertyName("proposalType")]
    public required string ProposalType { get; init; }
    
    [JsonPropertyName("votingMethod")]
    public required string VotingMethod { get; init; }
    
    [JsonPropertyName("votingThresholdPercent")]
    public decimal VotingThresholdPercent { get; init; } = 50.00m;
    
    [JsonPropertyName("quorumPercent")]
    public decimal QuorumPercent { get; init; } = 50.00m;
    
    [JsonPropertyName("votingStartUtc")]
    public DateTime VotingStartUtc { get; init; }
    
    [JsonPropertyName("votingEndUtc")]
    public DateTime VotingEndUtc { get; init; }
}

public sealed record VotingProposalDto
{
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("fundId")]
    public required string FundId { get; init; }
    
    [JsonPropertyName("title")]
    public required string Title { get; init; }
    
    [JsonPropertyName("description")]
    public required string Description { get; init; }
    
    [JsonPropertyName("proposalType")]
    public required string ProposalType { get; init; }
    
    [JsonPropertyName("votingMethod")]
    public required string VotingMethod { get; init; }
    
    [JsonPropertyName("votingThresholdPercent")]
    public decimal VotingThresholdPercent { get; init; }
    
    [JsonPropertyName("quorumPercent")]
    public decimal QuorumPercent { get; init; }
    
    [JsonPropertyName("createdBy")]
    public Guid CreatedBy { get; init; }
    
    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }
    
    [JsonPropertyName("votingStartUtc")]
    public DateTime VotingStartUtc { get; init; }
    
    [JsonPropertyName("votingEndUtc")]
    public DateTime VotingEndUtc { get; init; }
    
    [JsonPropertyName("status")]
    public required string Status { get; init; }
    
    [JsonPropertyName("totalEligibleVotes")]
    public decimal? TotalEligibleVotes { get; init; }
    
    [JsonPropertyName("totalVotesCast")]
    public decimal? TotalVotesCast { get; init; }
    
    [JsonPropertyName("votesFor")]
    public decimal? VotesFor { get; init; }
    
    [JsonPropertyName("votesAgainst")]
    public decimal? VotesAgainst { get; init; }
    
    [JsonPropertyName("votesAbstain")]
    public decimal? VotesAbstain { get; init; }
    
    [JsonPropertyName("resultCalculatedAtUtc")]
    public DateTime? ResultCalculatedAtUtc { get; init; }
    
    [JsonPropertyName("decisionNotes")]
    public string? DecisionNotes { get; init; }
}

public sealed record VotingProposalsQuery
{
    public string? FundId { get; init; }
    public string? Status { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record VotingProposalResultDto
{
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("totalEligibleVotes")]
    public decimal TotalEligibleVotes { get; init; }
    
    [JsonPropertyName("totalVotesCast")]
    public decimal TotalVotesCast { get; init; }
    
    [JsonPropertyName("votesFor")]
    public decimal VotesFor { get; init; }
    
    [JsonPropertyName("votesAgainst")]
    public decimal VotesAgainst { get; init; }
    
    [JsonPropertyName("votesAbstain")]
    public decimal VotesAbstain { get; init; }
    
    [JsonPropertyName("participationRate")]
    public decimal ParticipationRate { get; init; }
    
    [JsonPropertyName("forPercentage")]
    public decimal ForPercentage { get; init; }
    
    [JsonPropertyName("againstPercentage")]
    public decimal AgainstPercentage { get; init; }
    
    [JsonPropertyName("abstainPercentage")]
    public decimal AbstainPercentage { get; init; }
    
    [JsonPropertyName("meetsQuorum")]
    public bool MeetsQuorum { get; init; }
    
    [JsonPropertyName("meetsThreshold")]
    public bool MeetsThreshold { get; init; }
    
    [JsonPropertyName("result")]
    public required string Result { get; init; }
    
    [JsonPropertyName("calculatedAtUtc")]
    public DateTime CalculatedAtUtc { get; init; }
}

#endregion

#region Voting Option DTOs

public sealed record VotingOptionDto
{
    [JsonPropertyName("optionId")]
    public Guid OptionId { get; init; }
    
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("optionValue")]
    public required string OptionValue { get; init; }
    
    [JsonPropertyName("displayLabel")]
    public required string DisplayLabel { get; init; }
    
    [JsonPropertyName("description")]
    public string? Description { get; init; }
    
    [JsonPropertyName("sortOrder")]
    public int SortOrder { get; init; }
}

#endregion

#region Vote DTOs

public sealed record CastVoteDto
{
    [JsonPropertyName("optionValue")]
    public required string OptionValue { get; init; }
    
    [JsonPropertyName("voteReason")]
    public string? VoteReason { get; init; }
}

public sealed record VoteDto
{
    [JsonPropertyName("voteId")]
    public Guid VoteId { get; init; }
    
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("investorId")]
    public Guid InvestorId { get; init; }
    
    [JsonPropertyName("optionId")]
    public Guid OptionId { get; init; }
    
    [JsonPropertyName("voteValue")]
    public required string VoteValue { get; init; }
    
    [JsonPropertyName("voteWeight")]
    public decimal VoteWeight { get; init; }
    
    [JsonPropertyName("voteReason")]
    public string? VoteReason { get; init; }
    
    [JsonPropertyName("submittedAtUtc")]
    public DateTime SubmittedAtUtc { get; init; }
}

public sealed record VotesQuery
{
    public Guid? InvestorId { get; init; }
    public string? VoteValue { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record InvestorVoteDto
{
    [JsonPropertyName("voteId")]
    public Guid VoteId { get; init; }
    
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("voteValue")]
    public required string VoteValue { get; init; }
    
    [JsonPropertyName("voteWeight")]
    public decimal VoteWeight { get; init; }
    
    [JsonPropertyName("voteReason")]
    public string? VoteReason { get; init; }
    
    [JsonPropertyName("submittedAtUtc")]
    public DateTime SubmittedAtUtc { get; init; }
}

#endregion

#region Investor Meeting DTOs

public sealed record InvestorMeetingCreateDto
{
    [JsonPropertyName("fundId")]
    public required string FundId { get; init; }
    
    [JsonPropertyName("title")]
    public required string Title { get; init; }
    
    [JsonPropertyName("description")]
    public string? Description { get; init; }
    
    [JsonPropertyName("meetingType")]
    public required string MeetingType { get; init; }
    
    [JsonPropertyName("meetingDateUtc")]
    public DateTime MeetingDateUtc { get; init; }
    
    [JsonPropertyName("durationMinutes")]
    public int DurationMinutes { get; init; } = 60;
    
    [JsonPropertyName("locationDetails")]
    public string? LocationDetails { get; init; }
    
    [JsonPropertyName("virtualMeetingLink")]
    public string? VirtualMeetingLink { get; init; }
}

public sealed record InvestorMeetingDto
{
    [JsonPropertyName("meetingId")]
    public Guid MeetingId { get; init; }
    
    [JsonPropertyName("fundId")]
    public required string FundId { get; init; }
    
    [JsonPropertyName("title")]
    public required string Title { get; init; }
    
    [JsonPropertyName("description")]
    public string? Description { get; init; }
    
    [JsonPropertyName("meetingType")]
    public required string MeetingType { get; init; }
    
    [JsonPropertyName("meetingDateUtc")]
    public DateTime MeetingDateUtc { get; init; }
    
    [JsonPropertyName("durationMinutes")]
    public int DurationMinutes { get; init; }
    
    [JsonPropertyName("locationDetails")]
    public string? LocationDetails { get; init; }
    
    [JsonPropertyName("virtualMeetingLink")]
    public string? VirtualMeetingLink { get; init; }
    
    [JsonPropertyName("organizerId")]
    public Guid OrganizerId { get; init; }
    
    [JsonPropertyName("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }
    
    [JsonPropertyName("status")]
    public required string Status { get; init; }
    
    [JsonPropertyName("totalInvited")]
    public int? TotalInvited { get; init; }
    
    [JsonPropertyName("totalAttended")]
    public int? TotalAttended { get; init; }
}

public sealed record InvestorMeetingsQuery
{
    public string? FundId { get; init; }
    public string? Status { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record MeetingAttendanceUpdateDto
{
    [JsonPropertyName("investorId")]
    public Guid InvestorId { get; init; }
    
    [JsonPropertyName("attendanceStatus")]
    public required string AttendanceStatus { get; init; }
    
    [JsonPropertyName("checkInMethod")]
    public string? CheckInMethod { get; init; }
    
    [JsonPropertyName("proxyInvestorId")]
    public Guid? ProxyInvestorId { get; init; }
    
    [JsonPropertyName("notes")]
    public string? Notes { get; init; }
}

public sealed record MeetingAttendanceDto
{
    [JsonPropertyName("attendanceId")]
    public Guid AttendanceId { get; init; }
    
    [JsonPropertyName("meetingId")]
    public Guid MeetingId { get; init; }
    
    [JsonPropertyName("investorId")]
    public Guid InvestorId { get; init; }
    
    [JsonPropertyName("attendanceStatus")]
    public required string AttendanceStatus { get; init; }
    
    [JsonPropertyName("confirmedAtUtc")]
    public DateTime? ConfirmedAtUtc { get; init; }
    
    [JsonPropertyName("attendedAtUtc")]
    public DateTime? AttendedAtUtc { get; init; }
    
    [JsonPropertyName("checkInMethod")]
    public string? CheckInMethod { get; init; }
    
    [JsonPropertyName("proxyInvestorId")]
    public Guid? ProxyInvestorId { get; init; }
    
    [JsonPropertyName("notes")]
    public string? Notes { get; init; }
}

#endregion

#region Investor Voting Proposals Query

public sealed record InvestorVotingProposalsQuery
{
    public string? FundId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record InvestorVotingProposalDto
{
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("fundId")]
    public required string FundId { get; init; }
    
    [JsonPropertyName("title")]
    public required string Title { get; init; }
    
    [JsonPropertyName("description")]
    public required string Description { get; init; }
    
    [JsonPropertyName("proposalType")]
    public required string ProposalType { get; init; }
    
    [JsonPropertyName("votingMethod")]
    public required string VotingMethod { get; init; }
    
    [JsonPropertyName("votingThresholdPercent")]
    public decimal VotingThresholdPercent { get; init; }
    
    [JsonPropertyName("quorumPercent")]
    public decimal QuorumPercent { get; init; }
    
    [JsonPropertyName("votingStartUtc")]
    public DateTime VotingStartUtc { get; init; }
    
    [JsonPropertyName("votingEndUtc")]
    public DateTime VotingEndUtc { get; init; }
    
    [JsonPropertyName("status")]
    public required string Status { get; init; }
    
    [JsonPropertyName("timeRemaining")]
    public TimeSpan? TimeRemaining { get; init; }
    
    [JsonPropertyName("hasVoted")]
    public bool HasVoted { get; init; }
    
    [JsonPropertyName("myVote")]
    public string? MyVote { get; init; }
    
    [JsonPropertyName("myVoteWeight")]
    public decimal MyVoteWeight { get; init; }
}

#endregion

#region Voting Eligibility DTO

public sealed record VotingEligibilityDto
{
    [JsonPropertyName("eligibilityId")]
    public Guid EligibilityId { get; init; }
    
    [JsonPropertyName("proposalId")]
    public Guid ProposalId { get; init; }
    
    [JsonPropertyName("investorId")]
    public Guid InvestorId { get; init; }
    
    [JsonPropertyName("isEligible")]
    public bool IsEligible { get; init; }
    
    [JsonPropertyName("eligibilityReason")]
    public string? EligibilityReason { get; init; }
    
    [JsonPropertyName("certificateUnits")]
    public decimal CertificateUnits { get; init; }
    
    [JsonPropertyName("voteWeight")]
    public decimal VoteWeight { get; init; }
    
    [JsonPropertyName("snapshotTakenUtc")]
    public DateTime SnapshotTakenUtc { get; init; }
}

#endregion

#region Enums

public enum VotingProposalStatus
{
    DRAFT,
    PUBLISHED,
    VOTING_OPEN,
    VOTING_CLOSED,
    PASSED,
    FAILED,
    CANCELLED
}

public enum VotingProposalType
{
    FUND_MANAGER_CHANGE,
    INVESTMENT_STRATEGY_CHANGE,
    FEE_STRUCTURE_MODIFICATION,
    FUND_LIQUIDATION,
    GENERAL_RESOLUTION
}

public enum VotingMethod
{
    ONE_INVESTOR_ONE_VOTE,
    CERTIFICATE_WEIGHTED,
    HYBRID_QUORUM
}

public enum VoteValue
{
    FOR,
    AGAINST,
    ABSTAIN
}

public enum MeetingType
{
    VIRTUAL,
    PHYSICAL,
    HYBRID
}

public enum MeetingStatus
{
    SCHEDULED,
    IN_PROGRESS,
    COMPLETED,
    CANCELLED
}

public enum AttendanceStatus
{
    INVITED,
    CONFIRMED,
    ATTENDED,
    ABSENT,
    EXCUSED
}

public enum CheckInMethod
{
    VIRTUAL,
    PHYSICAL,
    PROXY
}

#endregion