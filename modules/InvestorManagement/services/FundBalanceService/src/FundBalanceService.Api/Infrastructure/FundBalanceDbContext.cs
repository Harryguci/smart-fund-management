using Microsoft.EntityFrameworkCore;
using FundBalanceService.Api.Entities;

namespace FundBalanceService.Api.Infrastructure;

public class FundBalanceDbContext : DbContext
{
    public FundBalanceDbContext(DbContextOptions<FundBalanceDbContext> options)
        : base(options)
    {
    }

    // Existing tables
    public DbSet<FundAdminSummary> FundAdminSummaries { get; set; } = null!;
    public DbSet<FundFlow> FundFlows { get; set; } = null!;
    public DbSet<InvestorWalletCredit> InvestorWalletCredits { get; set; } = null!;
    public DbSet<InvestorWalletBalance> InvestorWalletBalances { get; set; } = null!;
    public DbSet<InvestorCertificatePosition> InvestorCertificatePositions { get; set; } = null!;
    public DbSet<CertificateMovement> CertificateMovements { get; set; } = null!;
    public DbSet<CertificateRequest> CertificateRequests { get; set; } = null!;

    // Investor voting tables
    public DbSet<InvestorVotingProposal> InvestorVotingProposals { get; set; } = null!;
    public DbSet<InvestorVotingOption> InvestorVotingOptions { get; set; } = null!;
    public DbSet<InvestorVote> InvestorVotes { get; set; } = null!;
    public DbSet<InvestorVotingMeeting> InvestorVotingMeetings { get; set; } = null!;
    public DbSet<InvestorMeetingAttendance> InvestorMeetingAttendances { get; set; } = null!;
    public DbSet<MeetingProposal> MeetingProposals { get; set; } = null!;
    public DbSet<InvestorVotingEligibility> InvestorVotingEligibility { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Set schema for all tables
        modelBuilder.HasDefaultSchema("fund_balance");

        // Configure composite primary keys
        modelBuilder.Entity<InvestorWalletBalance>()
            .HasKey(e => new { e.InvestorId, e.Currency });

        modelBuilder.Entity<InvestorCertificatePosition>()
            .HasKey(e => new { e.InvestorId, e.FundId });

        modelBuilder.Entity<MeetingProposal>()
            .HasKey(e => new { e.MeetingId, e.ProposalId });

        // Configure InvestorVotingOption relationships
        modelBuilder.Entity<InvestorVotingOption>()
            .HasOne(o => o.Proposal)
            .WithMany(p => p.VotingOptions)
            .HasForeignKey(o => o.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure InvestorVote relationships
        modelBuilder.Entity<InvestorVote>()
            .HasOne(v => v.Proposal)
            .WithMany(p => p.Votes)
            .HasForeignKey(v => v.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvestorVote>()
            .HasOne(v => v.Option)
            .WithMany(o => o.Votes)
            .HasForeignKey(v => v.OptionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure InvestorVotingEligibility relationships
        modelBuilder.Entity<InvestorVotingEligibility>()
            .HasOne(e => e.Proposal)
            .WithMany(p => p.VotingEligibility)
            .HasForeignKey(e => e.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure InvestorMeetingAttendance relationships
        modelBuilder.Entity<InvestorMeetingAttendance>()
            .HasOne(a => a.Meeting)
            .WithMany(m => m.Attendances)
            .HasForeignKey(a => a.MeetingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure MeetingProposal relationships
        modelBuilder.Entity<MeetingProposal>()
            .HasOne(mp => mp.Meeting)
            .WithMany(m => m.MeetingProposals)
            .HasForeignKey(mp => mp.MeetingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MeetingProposal>()
            .HasOne(mp => mp.Proposal)
            .WithMany(p => p.MeetingProposals)
            .HasForeignKey(mp => mp.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure unique constraints
        modelBuilder.Entity<InvestorVote>()
            .HasIndex(v => new { v.ProposalId, v.InvestorId })
            .IsUnique();

        modelBuilder.Entity<InvestorMeetingAttendance>()
            .HasIndex(a => new { a.MeetingId, a.InvestorId })
            .IsUnique();

        modelBuilder.Entity<InvestorVotingEligibility>()
            .HasIndex(e => new { e.ProposalId, e.InvestorId })
            .IsUnique();

        modelBuilder.Entity<CertificateMovement>()
            .HasIndex(cm => cm.IdempotencyKey)
            .IsUnique();

        modelBuilder.Entity<CertificateRequest>()
            .HasIndex(cr => cr.IdempotencyKey)
            .IsUnique();

        // Configure decimal precision
        modelBuilder.Entity<FundAdminSummary>()
            .Property(f => f.Nav)
            .HasPrecision(19, 4);

        modelBuilder.Entity<FundAdminSummary>()
            .Property(f => f.Aum)
            .HasPrecision(19, 4);

        modelBuilder.Entity<FundAdminSummary>()
            .Property(f => f.AumChange1d)
            .HasPrecision(19, 4);

        modelBuilder.Entity<FundAdminSummary>()
            .Property(f => f.CashPercentage)
            .HasPrecision(5, 2);

        modelBuilder.Entity<InvestorWalletCredit>()
            .Property(wc => wc.Amount)
            .HasPrecision(19, 4);

        modelBuilder.Entity<InvestorWalletBalance>()
            .Property(wb => wb.Balance)
            .HasPrecision(19, 4);

        modelBuilder.Entity<InvestorCertificatePosition>()
            .Property(ip => ip.UnitsBalance)
            .HasPrecision(19, 6);

        modelBuilder.Entity<CertificateMovement>()
            .Property(cm => cm.Units)
            .HasPrecision(19, 6);

        modelBuilder.Entity<CertificateMovement>()
            .Property(cm => cm.Amount)
            .HasPrecision(19, 4);

        modelBuilder.Entity<CertificateRequest>()
            .Property(cr => cr.Units)
            .HasPrecision(19, 6);

        modelBuilder.Entity<CertificateRequest>()
            .Property(cr => cr.Amount)
            .HasPrecision(19, 4);

        // Configure voting proposal decimal precision
        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.VotingThresholdPercent)
            .HasPrecision(5, 2);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.QuorumPercent)
            .HasPrecision(5, 2);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.TotalEligibleVotes)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.TotalVotesCast)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.VotesFor)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.VotesAgainst)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.VotesAbstain)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVote>()
            .Property(v => v.VoteWeight)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingEligibility>()
            .Property(e => e.CertificateUnits)
            .HasPrecision(19, 6);

        modelBuilder.Entity<InvestorVotingEligibility>()
            .Property(e => e.VoteWeight)
            .HasPrecision(19, 6);

        // Configure check constraints for voting proposal status
        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.Status)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.ProposalType)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVotingProposal>()
            .Property(p => p.VotingMethod)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVotingOption>()
            .Property(o => o.OptionValue)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVote>()
            .Property(v => v.VoteValue)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVotingMeeting>()
            .Property(m => m.MeetingType)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorVotingMeeting>()
            .Property(m => m.Status)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorMeetingAttendance>()
            .Property(a => a.AttendanceStatus)
            .HasConversion<string>();

        modelBuilder.Entity<InvestorMeetingAttendance>()
            .Property(a => a.CheckInMethod)
            .HasConversion<string>();

        // Configure indexes for performance
        modelBuilder.Entity<InvestorVotingProposal>()
            .HasIndex(p => new { p.FundId, p.Status, p.VotingEndUtc });

        modelBuilder.Entity<InvestorVotingProposal>()
            .HasIndex(p => new { p.VotingStartUtc, p.VotingEndUtc });

        modelBuilder.Entity<InvestorVote>()
            .HasIndex(v => new { v.ProposalId, v.InvestorId });

        modelBuilder.Entity<InvestorVote>()
            .HasIndex(v => v.IdempotencyKey);

        modelBuilder.Entity<InvestorVotingMeeting>()
            .HasIndex(m => new { m.FundId, m.MeetingDateUtc });

        modelBuilder.Entity<InvestorMeetingAttendance>()
            .HasIndex(a => new { a.MeetingId, a.InvestorId });

        modelBuilder.Entity<InvestorVotingEligibility>()
            .HasIndex(e => e.ProposalId);
    }
}