using Microsoft.EntityFrameworkCore;
using AccountingService.Domain.Accounting;

namespace AccountingService.EntityFrameworkCore;

public static class AccountingServiceDbContextModelCreatingExtensions
{
    public static void ConfigureAccountingService(this ModelBuilder builder)
    {
        builder.Entity<Fund>(b =>
        {
            b.ToTable("Funds", "accounting");
            b.Property(x => x.Code).IsRequired().HasMaxLength(32);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Currency).HasMaxLength(3);
        });

        builder.Entity<FundShareClass>(b =>
        {
            b.ToTable("FundShareClasses", "accounting");
            b.Property(x => x.ClassCode).IsRequired().HasMaxLength(32);
            b.Property(x => x.ClassName).HasMaxLength(256);
            b.Property(x => x.Currency).HasMaxLength(3);
            b.Property(x => x.InitialNav).HasColumnType("decimal(18,6)");
            b.Property(x => x.OutstandingShares).HasColumnType("bigint");
        });

        builder.Entity<Holding>(b =>
        {
            b.ToTable("Holdings", "accounting");
            b.Property(x => x.SecuritySymbol).IsRequired().HasMaxLength(32);
            b.Property(x => x.SecurityType).HasMaxLength(32);
            b.Property(x => x.Quantity).HasColumnType("decimal(18,6)");
            b.Property(x => x.CostBasis).HasColumnType("decimal(18,6)");
        });

        builder.Entity<Liability>(b =>
        {
            b.ToTable("Liabilities", "accounting");
            b.Property(x => x.LiabilityType).IsRequired().HasMaxLength(64);
            b.Property(x => x.Amount).HasColumnType("decimal(18,6)");
            b.Property(x => x.Currency).HasMaxLength(3);
            b.Property(x => x.Status).HasMaxLength(32);
        });

        builder.Entity<FundFeeSchedule>(b =>
        {
            b.ToTable("FundFeeSchedules", "accounting");
            b.Property(x => x.FundCode).IsRequired().HasMaxLength(32);
            b.Property(x => x.ManagementFeeRateAnnual).HasColumnType("decimal(18,8)");
            b.Property(x => x.CustodianFeeRateAnnual).HasColumnType("decimal(18,8)");
            b.Property(x => x.AdminFeeRateAnnual).HasColumnType("decimal(18,8)");
            b.Property(x => x.AuditorFeeRateAnnual).HasColumnType("decimal(18,8)");
        });

        builder.Entity<MarketPrice>(b =>
        {
            b.ToTable("MarketPrices", "accounting");
            b.Property(x => x.Symbol).IsRequired().HasMaxLength(16);
            b.Property(x => x.Price).HasColumnType("decimal(18,6)");
            b.Property(x => x.Currency).HasMaxLength(3);
            b.Property(x => x.Source).HasMaxLength(64);
        });

        builder.Entity<NavCalculation>(b =>
        {
            b.ToTable("NavCalculations", "accounting");
            b.Property(x => x.Status).HasMaxLength(32);
            b.Property(x => x.TotalAssets).HasColumnType("decimal(18,6)");
            b.Property(x => x.TotalLiabilities).HasColumnType("decimal(18,6)");
            b.Property(x => x.NavPerShare).HasColumnType("decimal(18,6)");
            b.Property(x => x.DetailsJson).HasColumnType("text");
        });
    }
}
