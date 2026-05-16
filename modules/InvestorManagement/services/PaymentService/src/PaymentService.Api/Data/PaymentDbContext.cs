using Microsoft.EntityFrameworkCore;
using PaymentService.Api.Models;

namespace PaymentService.Api.Data;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options)
        : base(options)
    {
    }

    public DbSet<PaymentTransaction> PaymentTransactions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId);

            entity.HasIndex(e => e.InvestorId);
            
            entity.HasIndex(e => e.IdempotencyKey)
                  .IsUnique();

            entity.Property(e => e.Amount)
                  .HasColumnType("decimal(18, 4)");

            entity.Property(e => e.Currency)
                  .HasMaxLength(3)
                  .HasDefaultValue("VND");

            entity.Property(e => e.IdempotencyKey)
                  .HasMaxLength(100);

            entity.Property(e => e.ExternalTransactionId)
                  .HasMaxLength(255);

            entity.Property(e => e.ReviewNote)
                  .HasMaxLength(1000);

            entity.Property(e => e.EvidenceReference)
                  .HasMaxLength(255);

            entity.Property(e => e.TransferReference)
                  .HasMaxLength(50);

            entity.Property(e => e.DepositFlow)
                  .HasMaxLength(20);

            entity.Property(e => e.ProviderRawStatus)
                  .HasMaxLength(100);

            entity.HasIndex(e => e.PayOsOrderCode)
                  .IsUnique()
                  .HasFilter("\"PayOsOrderCode\" IS NOT NULL");
        });
    }
}
