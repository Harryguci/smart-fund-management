using System;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using AccountingService.Domain.Accounting;

namespace AccountingService.EntityFrameworkCore;

[ConnectionStringName("AccountingService")]
public class AccountingServiceDbContext : AbpDbContext<AccountingServiceDbContext>
{
    public DbSet<Fund> Funds { get; set; }
    public DbSet<FundShareClass> FundShareClasses { get; set; }
    public DbSet<Holding> Holdings { get; set; }
    public DbSet<Liability> Liabilities { get; set; }
    public DbSet<FundFeeSchedule> FundFeeSchedules { get; set; }
    public DbSet<MarketPrice> MarketPrices { get; set; }
    public DbSet<NavCalculation> NavCalculations { get; set; }

    public AccountingServiceDbContext(DbContextOptions<AccountingServiceDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureAccountingService();
    }
}
