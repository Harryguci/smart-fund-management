using Microsoft.EntityFrameworkCore;

namespace TradingService.Api.Infrastructure;

internal sealed class TradingDbContext : DbContext
{
    public TradingDbContext(DbContextOptions<TradingDbContext> options) : base(options) { }

    public DbSet<Portfolio> Portfolios => Set<Portfolio>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<Execution> Executions => Set<Execution>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<CashLedger> CashLedger => Set<CashLedger>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("trading");

        modelBuilder.Entity<Portfolio>(b =>
        {
            b.ToTable("portfolios");
            b.HasKey(x => x.PortfolioId);
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            b.Property(x => x.FundId).HasColumnName("fund_id").HasMaxLength(50).IsRequired();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            b.Property(x => x.BaseCurrency).HasColumnName("base_currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            b.HasIndex(x => x.FundId).HasDatabaseName("ix_portfolios_fund_id");
        });

        modelBuilder.Entity<Order>(b =>
        {
            b.ToTable("orders");
            b.HasKey(x => x.OrderId);
            b.Property(x => x.OrderId).HasColumnName("order_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.Side).HasColumnName("side").HasMaxLength(10).IsRequired();
            b.Property(x => x.Symbol).HasColumnName("symbol").IsRequired();
            b.Property(x => x.OrderType).HasColumnName("order_type").HasMaxLength(20).IsRequired();
            b.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.LimitPrice).HasColumnName("limit_price").HasPrecision(18, 6);
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.SubmittedBy).HasColumnName("submitted_by");
            b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            b.Property(x => x.ApprovedBy).HasColumnName("approved_by");
            b.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            b.Property(x => x.CancelledBy).HasColumnName("cancelled_by");
            b.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            b.Property(x => x.CancelReason).HasColumnName("cancel_reason");
            b.Property(x => x.ExecutedQuantity).HasColumnName("executed_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.ExecutedNotional).HasColumnName("executed_notional").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.PortfolioId, x.Status }).HasDatabaseName("ix_orders_portfolio_status");
            b.HasIndex(x => new { x.Symbol, x.CreatedAt }).HasDatabaseName("ix_orders_symbol_created_at");
            b.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_orders_created_at");
        });

        modelBuilder.Entity<OrderStatusHistory>(b =>
        {
            b.ToTable("order_status_history");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.FromStatus).HasColumnName("from_status").HasMaxLength(30);
            b.Property(x => x.ToStatus).HasColumnName("to_status").HasMaxLength(30).IsRequired();
            b.Property(x => x.ChangedBy).HasColumnName("changed_by").IsRequired();
            b.Property(x => x.ChangedAt).HasColumnName("changed_at").IsRequired();
            b.Property(x => x.Note).HasColumnName("note");

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => new { x.OrderId, x.ChangedAt }).HasDatabaseName("ix_order_status_history_order_time");
        });

        modelBuilder.Entity<Execution>(b =>
        {
            b.ToTable("executions");
            b.HasKey(x => x.ExecutionId);
            b.Property(x => x.ExecutionId).HasColumnName("execution_id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.ExecutedQty).HasColumnName("executed_qty").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.ExecutedPrice).HasColumnName("executed_price").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.ExecutedAt).HasColumnName("executed_at").IsRequired();
            b.Property(x => x.Venue).HasColumnName("venue");
            b.Property(x => x.RecordedBy).HasColumnName("recorded_by").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => new { x.OrderId, x.ExecutedAt }).HasDatabaseName("ix_executions_order_time");
        });

        modelBuilder.Entity<Position>(b =>
        {
            b.ToTable("positions");
            b.HasKey(x => new { x.PortfolioId, x.Symbol });
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            b.Property(x => x.Symbol).HasColumnName("symbol");
            b.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.AvgCost).HasColumnName("avg_cost").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_positions_portfolio");
        });

        modelBuilder.Entity<CashLedger>(b =>
        {
            b.ToTable("cash_ledger");
            b.HasKey(x => new { x.PortfolioId, x.Currency });
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id");
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10);
            b.Property(x => x.Balance).HasColumnName("balance").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
        });
    }
}

internal sealed class Portfolio
{
    public Guid PortfolioId { get; set; }
    public string FundId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string BaseCurrency { get; set; } = "USD";
    public string Status { get; set; } = "Active";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class Order
{
    public Guid OrderId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Side { get; set; } = "Buy";
    public string Symbol { get; set; } = string.Empty;
    public string OrderType { get; set; } = "Market";
    public decimal Quantity { get; set; }
    public decimal? LimitPrice { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public decimal ExecutedQuantity { get; set; }
    public decimal ExecutedNotional { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class OrderStatusHistory
{
    public long Id { get; set; }
    public Guid OrderId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public string? Note { get; set; }
}

internal sealed class Execution
{
    public Guid ExecutionId { get; set; }
    public Guid OrderId { get; set; }
    public decimal ExecutedQty { get; set; }
    public decimal ExecutedPrice { get; set; }
    public DateTimeOffset ExecutedAt { get; set; }
    public string? Venue { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class Position
{
    public Guid PortfolioId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal AvgCost { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class CashLedger
{
    public Guid PortfolioId { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal Balance { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

