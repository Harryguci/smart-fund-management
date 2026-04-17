using InvestorProfileService.Domain.DashboardPreferences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace InvestorProfileService.EntityFrameworkCore
{
    public class DashboardPreferencesConfiguration : IEntityTypeConfiguration<DashboardPreferences>
    {
        public void Configure(EntityTypeBuilder<DashboardPreferences> builder)
        {
            builder.ToTable("DashboardPreferences");
            
            builder.ConfigureByConvention();
            
            builder.Property(x => x.InvestorId)
                .IsRequired();
            
            builder.Property(x => x.WatchlistSymbols)
                .IsRequired()
                .HasMaxLength(2000)
                .HasDefaultValue("[]");
            
            builder.Property(x => x.WidgetLayout)
                .IsRequired()
                .HasMaxLength(4000)
                .HasDefaultValue("{}");
            
            builder.Property(x => x.SelectedBenchmarks)
                .IsRequired()
                .HasMaxLength(2000)
                .HasDefaultValue("[]");
            
            builder.Property(x => x.RefreshMode)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("polling");
            
            builder.Property(x => x.DefaultSymbols)
                .IsRequired()
                .HasMaxLength(2000)
                .HasDefaultValue("[\"AAPL\",\"IVV\",\"MSFT\"]");
            
            // Create a unique index on InvestorId to ensure one preferences per investor
            builder.HasIndex(x => x.InvestorId)
                .IsUnique();
        }
    }
}
