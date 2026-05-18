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
    public DbSet<PortfolioMoneyFlow> PortfolioMoneyFlows => Set<PortfolioMoneyFlow>();
    public DbSet<AllocationPlan> AllocationPlans => Set<AllocationPlan>();
    public DbSet<AllocationTarget> AllocationTargets => Set<AllocationTarget>();
    public DbSet<AllocationAnalysis> AllocationAnalyses => Set<AllocationAnalysis>();
    public DbSet<FundCertificateType> FundCertificateTypes => Set<FundCertificateType>();
    public DbSet<FundCertificateBalance> FundCertificateBalances => Set<FundCertificateBalance>();
    public DbSet<FundCertificateTransfer> FundCertificateTransfers => Set<FundCertificateTransfer>();
    public DbSet<FundCertificateTransferHistory> FundCertificateTransferHistory => Set<FundCertificateTransferHistory>();
    public DbSet<VenueConnection> VenueConnections => Set<VenueConnection>();
    public DbSet<ExternalOrderMapping> ExternalOrderMappings => Set<ExternalOrderMapping>();
    public DbSet<OrderStatusUpdate> OrderStatusUpdates => Set<OrderStatusUpdate>();
    public DbSet<VenueAdapter> VenueAdapters => Set<VenueAdapter>();
    public DbSet<LiquidationPlan> LiquidationPlans => Set<LiquidationPlan>();
    public DbSet<LiquidationTask> LiquidationTasks => Set<LiquidationTask>();
    public DbSet<TaxLot> TaxLots => Set<TaxLot>();
    public DbSet<TaxLotAssignment> TaxLotAssignments => Set<TaxLotAssignment>();
    public DbSet<BulkOrderBatch> BulkOrderBatches => Set<BulkOrderBatch>();

    // Phase 3: Rebalancing Engine Entities
    public DbSet<RebalanceRun> RebalanceRuns => Set<RebalanceRun>();
    public DbSet<RebalanceOrder> RebalanceOrders => Set<RebalanceOrder>();
    public DbSet<RebalanceThreshold> RebalanceThresholds => Set<RebalanceThreshold>();
    public DbSet<RebalanceSchedule> RebalanceSchedules => Set<RebalanceSchedule>();

    // Phase 4: Enhanced Order Types & Settlement Entities
    public DbSet<OrderAmendment> OrderAmendments => Set<OrderAmendment>();
    public DbSet<OrderCommission> OrderCommissions => Set<OrderCommission>();
    public DbSet<SettlementBatch> SettlementBatches => Set<SettlementBatch>();
    public DbSet<SettlementBatchItem> SettlementBatchItems => Set<SettlementBatchItem>();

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
            b.Property(x => x.AssetClass).HasColumnName("asset_class").HasMaxLength(20).IsRequired().HasDefaultValue("Stock");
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

            // Phase 4: Enhanced Order Types
            b.Property(x => x.TimeInForce).HasColumnName("time_in_force").HasMaxLength(10);
            b.Property(x => x.StopPrice).HasColumnName("stop_price").HasPrecision(18, 6);
            b.Property(x => x.TrailingStopPercent).HasColumnName("trailing_stop_percent").HasPrecision(5, 2);
            b.Property(x => x.StopTriggered).HasColumnName("stop_triggered");
            b.Property(x => x.StopTriggeredAt).HasColumnName("stop_triggered_at");
            b.Property(x => x.OriginalOrderType).HasColumnName("original_order_type").HasMaxLength(20);
            b.Property(x => x.SettlementDate).HasColumnName("settlement_date");
            b.Property(x => x.CommissionAmount).HasColumnName("commission_amount").HasPrecision(19, 6);
            b.Property(x => x.CommissionCurrency).HasColumnName("commission_currency").HasMaxLength(10);
            b.Property(x => x.ParentOrderId).HasColumnName("parent_order_id");
            b.Property(x => x.TriggeredByStopOrderId).HasColumnName("triggered_by_stop_order_id");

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
            b.Property(x => x.AssetClass).HasColumnName("asset_class").HasMaxLength(20).IsRequired().HasDefaultValue("Stock");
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

        modelBuilder.Entity<PortfolioMoneyFlow>(b =>
        {
            b.ToTable("portfolio_money_flows");
            b.HasKey(x => x.EntryId);
            b.Property(x => x.EntryId).HasColumnName("entry_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.FundId).HasColumnName("fund_id").HasMaxLength(50).IsRequired();
            b.Property(x => x.EntryType).HasColumnName("entry_type").HasMaxLength(40).IsRequired();
            b.Property(x => x.Direction).HasColumnName("direction").HasMaxLength(10).IsRequired();
            b.Property(x => x.Amount).HasColumnName("amount").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.OccurredAt).HasColumnName("occurred_at").IsRequired();
            b.Property(x => x.Source).HasColumnName("source").HasMaxLength(255);
            b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(255);
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.SourceOrderId).HasColumnName("source_order_id");
            b.Property(x => x.SourceExecutionId).HasColumnName("source_execution_id");
            b.Property(x => x.IsSystemGenerated).HasColumnName("is_system_generated").IsRequired();
            b.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(255).IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.SourceOrderId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasOne<Execution>()
                .WithMany()
                .HasForeignKey(x => x.SourceExecutionId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => new { x.PortfolioId, x.OccurredAt }).HasDatabaseName("ix_portfolio_money_flows_portfolio_time");
            b.HasIndex(x => x.SourceExecutionId)
                .HasDatabaseName("ux_portfolio_money_flows_source_execution")
                .IsUnique()
                .HasFilter("source_execution_id is not null");
        });

        modelBuilder.Entity<AllocationPlan>(b =>
        {
            b.ToTable("allocation_plans");
            b.HasKey(x => x.PlanId);
            b.Property(x => x.PlanId).HasColumnName("plan_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            b.Property(x => x.Description).HasColumnName("description");
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.TargetDate).HasColumnName("target_date");
            b.Property(x => x.CurrentDeviation).HasColumnName("current_deviation").HasPrecision(5, 2);
            b.Property(x => x.TotalTargetPercentage).HasColumnName("total_target_percentage").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_allocation_plans_portfolio");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_allocation_plans_status");
            b.HasIndex(x => new { x.PortfolioId, x.Status }).HasDatabaseName("ix_allocation_plans_portfolio_status");
        });

        modelBuilder.Entity<AllocationTarget>(b =>
        {
            b.ToTable("allocation_targets");
            b.HasKey(x => x.TargetId);
            b.Property(x => x.TargetId).HasColumnName("target_id");
            b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
            b.Property(x => x.Category).HasColumnName("category").HasMaxLength(50).IsRequired();
            b.Property(x => x.Symbol).HasColumnName("symbol").HasMaxLength(50);
            b.Property(x => x.TargetPercentage).HasColumnName("target_percentage").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.MinPercentage).HasColumnName("min_percentage").HasPrecision(5, 2);
            b.Property(x => x.MaxPercentage).HasColumnName("max_percentage").HasPrecision(5, 2);
            b.Property(x => x.CurrentPercentage).HasColumnName("current_percentage").HasPrecision(5, 2);
            b.Property(x => x.Deviation).HasColumnName("deviation").HasPrecision(5, 2);
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<AllocationPlan>()
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.PlanId).HasDatabaseName("ix_allocation_targets_plan");
            b.HasIndex(x => x.Category).HasDatabaseName("ix_allocation_targets_category");
            b.HasIndex(x => new { x.PlanId, x.Category }).HasDatabaseName("ix_allocation_targets_plan_category");
        });

        modelBuilder.Entity<AllocationAnalysis>(b =>
        {
            b.ToTable("allocation_analyses");
            b.HasKey(x => x.AnalysisId);
            b.Property(x => x.AnalysisId).HasColumnName("analysis_id");
            b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
            b.Property(x => x.AnalysisDate).HasColumnName("analysis_date").IsRequired();
            b.Property(x => x.TotalPortfolioValue).HasColumnName("total_portfolio_value").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.TotalDeviation).HasColumnName("total_deviation").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.IsWithinTolerance).HasColumnName("is_within_tolerance").IsRequired();
            b.Property(x => x.ToleranceThreshold).HasColumnName("tolerance_threshold").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.RecommendationsJson).HasColumnName("recommendations_json");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<AllocationPlan>()
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.PlanId).HasDatabaseName("ix_allocation_analyses_plan");
            b.HasIndex(x => x.AnalysisDate).HasDatabaseName("ix_allocation_analyses_date");
        });

        // Fund Certificate Type Configuration
        modelBuilder.Entity<FundCertificateType>(b =>
        {
            b.ToTable("fund_certificate_types");
            b.HasKey(x => x.TypeId);
            b.Property(x => x.TypeId).HasColumnName("type_id");
            b.Property(x => x.FundId).HasColumnName("fund_id").HasMaxLength(50).IsRequired();
            b.Property(x => x.CertificateCode).HasColumnName("certificate_code").HasMaxLength(50).IsRequired();
            b.Property(x => x.CertificateName).HasColumnName("certificate_name").HasMaxLength(255).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.UnitNav).HasColumnName("unit_nav").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasIndex(x => x.FundId).HasDatabaseName("ix_fund_certificate_types_fund_id");
            b.HasIndex(x => x.CertificateCode).HasDatabaseName("ix_fund_certificate_types_code").IsUnique();
            b.HasIndex(x => x.IsActive).HasDatabaseName("ix_fund_certificate_types_active");
        });

        // Fund Certificate Balance Configuration
        modelBuilder.Entity<FundCertificateBalance>(b =>
        {
            b.ToTable("fund_certificate_balances");
            b.HasKey(x => x.BalanceId);
            b.Property(x => x.BalanceId).HasColumnName("balance_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.CertificateTypeId).HasColumnName("certificate_type_id").IsRequired();
            b.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.AvailableQuantity).HasColumnName("available_quantity").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.PendingInQuantity).HasColumnName("pending_in_quantity").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.PendingOutQuantity).HasColumnName("pending_out_quantity").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.LastValuationDate).HasColumnName("last_valuation_date");
            b.Property(x => x.LastValuationPrice).HasColumnName("last_valuation_price").HasPrecision(19, 6);
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<FundCertificateType>()
                .WithMany()
                .HasForeignKey(x => x.CertificateTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.PortfolioId, x.CertificateTypeId })
                .HasDatabaseName("ix_fund_certificate_balances_portfolio_certificate")
                .IsUnique();
            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_fund_certificate_balances_portfolio");
            b.HasIndex(x => x.CertificateTypeId).HasDatabaseName("ix_fund_certificate_balances_certificate");
        });

        // Fund Certificate Transfer Configuration
        modelBuilder.Entity<FundCertificateTransfer>(b =>
        {
            b.ToTable("fund_certificate_transfers");
            b.HasKey(x => x.TransferId);
            b.Property(x => x.TransferId).HasColumnName("transfer_id");
            b.Property(x => x.TransferType).HasColumnName("transfer_type").HasMaxLength(30).IsRequired();
            b.Property(x => x.CertificateTypeId).HasColumnName("certificate_type_id").IsRequired();
            b.Property(x => x.SourcePortfolioId).HasColumnName("source_portfolio_id");
            b.Property(x => x.TargetPortfolioId).HasColumnName("target_portfolio_id");
            b.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(19, 6);
            b.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(19, 4);
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            b.Property(x => x.TransferDate).HasColumnName("transfer_date").IsRequired();
            b.Property(x => x.SettlementDate).HasColumnName("settlement_date");
            b.Property(x => x.ReferenceNumber).HasColumnName("reference_number").HasMaxLength(100);
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.SubmittedBy).HasColumnName("submitted_by");
            b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            b.Property(x => x.ApprovedBy).HasColumnName("approved_by");
            b.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            b.Property(x => x.SettledBy).HasColumnName("settled_by");
            b.Property(x => x.SettledAt).HasColumnName("settled_at");
            b.Property(x => x.CancelledBy).HasColumnName("cancelled_by");
            b.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            b.Property(x => x.CancelReason).HasColumnName("cancel_reason");
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<FundCertificateType>()
                .WithMany()
                .HasForeignKey(x => x.CertificateTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.SourcePortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.TargetPortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => new { x.CertificateTypeId, x.Status }).HasDatabaseName("ix_fund_certificate_transfers_certificate_status");
            b.HasIndex(x => new { x.TransferDate, x.Status }).HasDatabaseName("ix_fund_certificate_transfers_date_status");
            b.HasIndex(x => x.SourcePortfolioId).HasDatabaseName("ix_fund_certificate_transfers_source");
            b.HasIndex(x => x.TargetPortfolioId).HasDatabaseName("ix_fund_certificate_transfers_target");
            b.HasIndex(x => x.ReferenceNumber).HasDatabaseName("ix_fund_certificate_transfers_reference").IsUnique();
            b.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_fund_certificate_transfers_created");
        });

        // Fund Certificate Transfer History Configuration
        modelBuilder.Entity<FundCertificateTransferHistory>(b =>
        {
            b.ToTable("fund_certificate_transfer_history");
            b.HasKey(x => x.HistoryId);
            b.Property(x => x.HistoryId).HasColumnName("history_id");
            b.Property(x => x.TransferId).HasColumnName("transfer_id").IsRequired();
            b.Property(x => x.FromStatus).HasColumnName("from_status").HasMaxLength(30);
            b.Property(x => x.ToStatus).HasColumnName("to_status").HasMaxLength(30).IsRequired();
            b.Property(x => x.ChangedBy).HasColumnName("changed_by").IsRequired();
            b.Property(x => x.ChangedAt).HasColumnName("changed_at").IsRequired();
            b.Property(x => x.Note).HasColumnName("note");
            b.Property(x => x.Metadata).HasColumnName("metadata");

            b.HasOne<FundCertificateTransfer>()
                .WithMany()
                .HasForeignKey(x => x.TransferId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => new { x.TransferId, x.ChangedAt }).HasDatabaseName("ix_fund_certificate_transfer_history_transfer_time");
        });

        // Phase 3.2: Real-time Order Matching Status Tracking Configuration

        // Venue Connection Configuration
        modelBuilder.Entity<VenueConnection>(b =>
        {
            b.ToTable("venue_connections");
            b.HasKey(x => x.VenueId);
            b.Property(x => x.VenueId).HasColumnName("venue_id");
            b.Property(x => x.VenueName).HasColumnName("venue_name").HasMaxLength(100).IsRequired();
            b.Property(x => x.VenueType).HasColumnName("venue_type").HasMaxLength(50).IsRequired();
            b.Property(x => x.BaseUrl).HasColumnName("base_url").HasMaxLength(500);
            b.Property(x => x.ApiKey).HasColumnName("api_key").HasMaxLength(500);
            b.Property(x => x.SecretKey).HasColumnName("secret_key").HasMaxLength(500);
            b.Property(x => x.ApiVersion).HasColumnName("api_version").HasMaxLength(50);
            b.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();
            b.Property(x => x.ConnectionStatus).HasColumnName("connection_status").HasMaxLength(50).IsRequired();
            b.Property(x => x.LastConnectedAt).HasColumnName("last_connected_at");
            b.Property(x => x.LastErrorAt).HasColumnName("last_error_at");
            b.Property(x => x.LastErrorMessage).HasColumnName("last_error_message");
            b.Property(x => x.RateLimitPerMinute).HasColumnName("rate_limit_per_minute").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            b.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(100);
            b.Property(x => x.UpdatedBy).HasColumnName("updated_by").HasMaxLength(100);

            b.HasIndex(x => x.VenueType).HasDatabaseName("ix_venue_connections_type");
            b.HasIndex(x => x.IsActive).HasDatabaseName("ix_venue_connections_active");
            b.HasIndex(x => x.ConnectionStatus).HasDatabaseName("ix_venue_connections_status");
        });

        // External Order Mapping Configuration
        modelBuilder.Entity<ExternalOrderMapping>(b =>
        {
            b.ToTable("external_order_mappings");
            b.HasKey(x => x.MappingId);
            b.Property(x => x.MappingId).HasColumnName("mapping_id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.VenueId).HasColumnName("venue_id").IsRequired();
            b.Property(x => x.ExternalOrderId).HasColumnName("external_order_id").HasMaxLength(200).IsRequired();
            b.Property(x => x.ExternalOrderReference).HasColumnName("external_order_reference").HasMaxLength(200);
            b.Property(x => x.StatusSyncStatus).HasColumnName("status_sync_status").HasMaxLength(50).IsRequired();
            b.Property(x => x.LastSyncedAt).HasColumnName("last_synced_at");
            b.Property(x => x.LastSyncError).HasColumnName("last_sync_error");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<VenueConnection>()
                .WithMany()
                .HasForeignKey(x => x.VenueId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_external_order_mappings_order_id");
            b.HasIndex(x => x.VenueId).HasDatabaseName("ix_external_order_mappings_venue_id");
            b.HasIndex(x => x.ExternalOrderId).HasDatabaseName("ix_external_order_mappings_external_order_id");
            b.HasIndex(x => new { x.VenueId, x.ExternalOrderId })
                .HasDatabaseName("ix_external_order_mappings_venue_external")
                .IsUnique();
        });

        // Order Status Update Configuration
        modelBuilder.Entity<OrderStatusUpdate>(b =>
        {
            b.ToTable("order_status_updates");
            b.HasKey(x => x.UpdateId);
            b.Property(x => x.UpdateId).HasColumnName("update_id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.ExternalOrderId).HasColumnName("external_order_id").HasMaxLength(200);
            b.Property(x => x.VenueId).HasColumnName("venue_id");
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.ExternalStatus).HasColumnName("external_status").HasMaxLength(100);
            b.Property(x => x.StatusReason).HasColumnName("status_reason");
            b.Property(x => x.FilledQuantity).HasColumnName("filled_quantity").HasPrecision(20, 8);
            b.Property(x => x.RemainingQuantity).HasColumnName("remaining_quantity").HasPrecision(20, 8);
            b.Property(x => x.AveragePrice).HasColumnName("average_price").HasPrecision(20, 8);
            b.Property(x => x.UpdateSource).HasColumnName("update_source").HasMaxLength(50).IsRequired();
            b.Property(x => x.ReceivedAt).HasColumnName("received_at").IsRequired();
            b.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            b.Property(x => x.ProcessedSuccessfully).HasColumnName("processed_successfully");
            b.Property(x => x.ErrorMessage).HasColumnName("error_message");
            b.Property(x => x.RawUpdateData).HasColumnName("raw_update_data");

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<VenueConnection>()
                .WithMany()
                .HasForeignKey(x => x.VenueId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_order_status_updates_order_id");
            b.HasIndex(x => x.ReceivedAt).HasDatabaseName("ix_order_status_updates_received_at");
            b.HasIndex(x => x.VenueId).HasDatabaseName("ix_order_status_updates_venue_id");
            b.HasIndex(x => new { x.OrderId, x.ReceivedAt }).HasDatabaseName("ix_order_status_updates_order_time");
        });

        // Venue Adapter Configuration
        modelBuilder.Entity<VenueAdapter>(b =>
        {
            b.ToTable("venue_adapters");
            b.HasKey(x => x.AdapterId);
            b.Property(x => x.AdapterId).HasColumnName("adapter_id");
            b.Property(x => x.VenueId).HasColumnName("venue_id").IsRequired();
            b.Property(x => x.AdapterType).HasColumnName("adapter_type").HasMaxLength(50).IsRequired();
            b.Property(x => x.Configuration).HasColumnName("configuration").IsRequired();
            b.Property(x => x.IsEnabled).HasColumnName("is_enabled").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<VenueConnection>()
                .WithMany()
                .HasForeignKey(x => x.VenueId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.VenueId).HasDatabaseName("ix_venue_adapters_venue");
            b.HasIndex(x => x.AdapterType).HasDatabaseName("ix_venue_adapters_type");
            b.HasIndex(x => x.IsEnabled).HasDatabaseName("ix_venue_adapters_enabled");
        });

        // Phase 3.3: Divestment & Asset Liquidation Management Configuration
        modelBuilder.Entity<LiquidationPlan>(b =>
        {
            b.ToTable("liquidation_plans");
            b.HasKey(x => x.PlanId);
            b.Property(x => x.PlanId).HasColumnName("plan_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            b.Property(x => x.Description).HasColumnName("description");
            b.Property(x => x.LiquidationType).HasColumnName("liquidation_type").HasMaxLength(50).IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.TargetPercentage).HasColumnName("target_percentage").HasPrecision(5, 2);
            b.Property(x => x.TargetAmount).HasColumnName("target_amount").HasPrecision(19, 4);
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.TargetCompletionDate).HasColumnName("target_completion_date");
            b.Property(x => x.TaxLotStrategy).HasColumnName("tax_lot_strategy").HasMaxLength(50).IsRequired();
            b.Property(x => x.AllowPartialExecution).HasColumnName("allow_partial_execution").IsRequired();
            b.Property(x => x.ComplianceStatus).HasColumnName("compliance_status").HasMaxLength(50);
            b.Property(x => x.ComplianceNotes).HasColumnName("compliance_notes");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(100).IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.SubmittedBy).HasColumnName("submitted_by").HasMaxLength(100);
            b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            b.Property(x => x.ApprovedBy).HasColumnName("approved_by").HasMaxLength(100);
            b.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            b.Property(x => x.ExecutedBy).HasColumnName("executed_by").HasMaxLength(100);
            b.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            b.Property(x => x.CancelledBy).HasColumnName("cancelled_by").HasMaxLength(100);
            b.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            b.Property(x => x.CancelReason).HasColumnName("cancel_reason");
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.TotalTargetValue).HasColumnName("total_target_value").HasPrecision(19, 4);
            b.Property(x => x.ExecutedValue).HasColumnName("executed_value").HasPrecision(19, 4).IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_liquidation_plans_portfolio");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_liquidation_plans_status");
            b.HasIndex(x => x.LiquidationType).HasDatabaseName("ix_liquidation_plans_type");
            b.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_liquidation_plans_created");
            b.HasIndex(x => new { x.PortfolioId, x.Status }).HasDatabaseName("ix_liquidation_plans_portfolio_status");
        });

        modelBuilder.Entity<LiquidationTask>(b =>
        {
            b.ToTable("liquidation_tasks");
            b.HasKey(x => x.TaskId);
            b.Property(x => x.TaskId).HasColumnName("task_id");
            b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
            b.Property(x => x.Symbol).HasColumnName("symbol").HasMaxLength(50).IsRequired();
            b.Property(x => x.TargetQuantity).HasColumnName("target_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.ExecutedQuantity).HasColumnName("executed_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.TargetPrice).HasColumnName("target_price").HasPrecision(18, 6);
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.OrderBatchId).HasColumnName("order_batch_id").HasMaxLength(100);
            b.Property(x => x.GeneratedOrderCount).HasColumnName("generated_order_count").IsRequired();
            b.Property(x => x.CompletedOrderCount).HasColumnName("completed_order_count").IsRequired();
            b.Property(x => x.AverageExecutionPrice).HasColumnName("average_execution_price").HasPrecision(18, 6);
            b.Property(x => x.StartedAt).HasColumnName("started_at");
            b.Property(x => x.CompletedAt).HasColumnName("completed_at");
            b.Property(x => x.ErrorMessage).HasColumnName("error_message");
            b.Property(x => x.RetryCount).HasColumnName("retry_count").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");

            b.HasOne<LiquidationPlan>()
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.PlanId).HasDatabaseName("ix_liquidation_tasks_plan");
            b.HasIndex(x => x.Symbol).HasDatabaseName("ix_liquidation_tasks_symbol");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_liquidation_tasks_status");
            b.HasIndex(x => new { x.PlanId, x.Status }).HasDatabaseName("ix_liquidation_tasks_plan_status");
        });

        modelBuilder.Entity<TaxLot>(b =>
        {
            b.ToTable("tax_lots");
            b.HasKey(x => x.LotId);
            b.Property(x => x.LotId).HasColumnName("lot_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.Symbol).HasColumnName("symbol").HasMaxLength(50).IsRequired();
            b.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.CostBasis).HasColumnName("cost_basis").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.CostPerUnit).HasColumnName("cost_per_unit").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.PurchaseDate).HasColumnName("purchase_date").IsRequired();
            b.Property(x => x.SettlementDate).HasColumnName("settlement_date").IsRequired();
            b.Property(x => x.SourceExecutionId).HasColumnName("source_execution_id").HasMaxLength(100);
            b.Property(x => x.AvailableQuantity).HasColumnName("available_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.ReservedQuantity).HasColumnName("reserved_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_tax_lots_portfolio");
            b.HasIndex(x => x.Symbol).HasDatabaseName("ix_tax_lots_symbol");
            b.HasIndex(x => x.IsActive).HasDatabaseName("ix_tax_lots_active");
            b.HasIndex(x => new { x.PortfolioId, x.Symbol, x.IsActive }).HasDatabaseName("ix_tax_lots_portfolio_symbol_active");
        });

        modelBuilder.Entity<TaxLotAssignment>(b =>
        {
            b.ToTable("tax_lot_assignments");
            b.HasKey(x => x.AssignmentId);
            b.Property(x => x.AssignmentId).HasColumnName("assignment_id");
            b.Property(x => x.LotId).HasColumnName("lot_id").IsRequired();
            b.Property(x => x.TaskId).HasColumnName("task_id");
            b.Property(x => x.OrderId).HasColumnName("order_id");
            b.Property(x => x.AssignedQuantity).HasColumnName("assigned_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.AssignedAt).HasColumnName("assigned_at").IsRequired();
            b.Property(x => x.AssignedBy).HasColumnName("assigned_by").HasMaxLength(100).IsRequired();
            b.Property(x => x.IsReleased).HasColumnName("is_released").IsRequired();
            b.Property(x => x.ReleasedAt).HasColumnName("released_at");
            b.Property(x => x.ReleaseReason).HasColumnName("release_reason");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<TaxLot>()
                .WithMany()
                .HasForeignKey(x => x.LotId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<LiquidationTask>()
                .WithMany()
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => x.LotId).HasDatabaseName("ix_tax_lot_assignments_lot");
            b.HasIndex(x => x.TaskId).HasDatabaseName("ix_tax_lot_assignments_task");
            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_tax_lot_assignments_order");
            b.HasIndex(x => x.IsReleased).HasDatabaseName("ix_tax_lot_assignments_released");
        });

        // Bulk Order Batch Configuration
        modelBuilder.Entity<BulkOrderBatch>(b =>
        {
            b.ToTable("bulk_order_batches");
            b.HasKey(x => x.BatchId);
            b.Property(x => x.BatchId).HasColumnName("batch_id");
            b.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
            b.Property(x => x.TotalOrders).HasColumnName("total_orders").IsRequired();
            b.Property(x => x.CreatedOrders).HasColumnName("created_orders").IsRequired();
            b.Property(x => x.FailedOrders).HasColumnName("failed_orders").IsRequired();
            b.Property(x => x.TotalQuantity).HasColumnName("total_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.EstimatedProceeds).HasColumnName("estimated_proceeds").HasPrecision(19, 4);
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.CompletedAt).HasColumnName("completed_at");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(100).IsRequired();

            b.HasOne<LiquidationPlan>()
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.PlanId).HasDatabaseName("ix_bulk_order_batches_plan");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_bulk_order_batches_status");
            b.HasIndex(x => new { x.PlanId, x.Status }).HasDatabaseName("ix_bulk_order_batches_plan_status");
        });

        // ====================================================================
        // Phase 3: Rebalancing Engine Configuration
        // ====================================================================

        // Rebalance Run Configuration
        modelBuilder.Entity<RebalanceRun>(b =>
        {
            b.ToTable("rebalance_runs");
            b.HasKey(x => x.RunId);
            b.Property(x => x.RunId).HasColumnName("run_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.AllocationPlanId).HasColumnName("allocation_plan_id").IsRequired();
            b.Property(x => x.TriggerType).HasColumnName("trigger_type").HasMaxLength(50).IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            b.Property(x => x.TotalDeviationBefore).HasColumnName("total_deviation_before").HasPrecision(5, 2);
            b.Property(x => x.TotalDeviationAfter).HasColumnName("total_deviation_after").HasPrecision(5, 2);
            b.Property(x => x.TotalPortfolioValue).HasColumnName("total_portfolio_value").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.TotalOrders).HasColumnName("total_orders").IsRequired();
            b.Property(x => x.BuyOrders).HasColumnName("buy_orders").IsRequired();
            b.Property(x => x.SellOrders).HasColumnName("sell_orders").IsRequired();
            b.Property(x => x.EstimatedTurnover).HasColumnName("estimated_turnover").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.EstimatedCost).HasColumnName("estimated_cost").HasPrecision(19, 4);
            b.Property(x => x.ToleranceThreshold).HasColumnName("tolerance_threshold").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.IsWithinTolerance).HasColumnName("is_within_tolerance").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.ApprovedBy).HasColumnName("approved_by");
            b.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            b.Property(x => x.ExecutedBy).HasColumnName("executed_by");
            b.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            b.Property(x => x.CancelledBy).HasColumnName("cancelled_by");
            b.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
            b.Property(x => x.CancelReason).HasColumnName("cancel_reason");
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<AllocationPlan>()
                .WithMany()
                .HasForeignKey(x => x.AllocationPlanId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_rebalance_runs_portfolio");
            b.HasIndex(x => x.AllocationPlanId).HasDatabaseName("ix_rebalance_runs_allocation_plan");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_rebalance_runs_status");
            b.HasIndex(x => x.TriggerType).HasDatabaseName("ix_rebalance_runs_trigger_type");
            b.HasIndex(x => new { x.PortfolioId, x.Status }).HasDatabaseName("ix_rebalance_runs_portfolio_status");
            b.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_rebalance_runs_created_at");
        });

        // Rebalance Order Configuration
        modelBuilder.Entity<RebalanceOrder>(b =>
        {
            b.ToTable("rebalance_orders");
            b.HasKey(x => x.OrderId);
            b.Property(x => x.OrderId).HasColumnName("order_id");
            b.Property(x => x.RunId).HasColumnName("run_id").IsRequired();
            b.Property(x => x.TargetId).HasColumnName("target_id");
            b.Property(x => x.Category).HasColumnName("category").HasMaxLength(50).IsRequired();
            b.Property(x => x.Symbol).HasColumnName("symbol").HasMaxLength(50);
            b.Property(x => x.Action).HasColumnName("action").HasMaxLength(20).IsRequired();
            b.Property(x => x.CurrentPercentage).HasColumnName("current_percentage").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.TargetPercentage).HasColumnName("target_percentage").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.Deviation).HasColumnName("deviation").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.CurrentValue).HasColumnName("current_value").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.TargetValue).HasColumnName("target_value").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.EstimatedQuantity).HasColumnName("estimated_quantity").HasPrecision(18, 6).IsRequired();
            b.Property(x => x.EstimatedPrice).HasColumnName("estimated_price").HasPrecision(18, 6);
            b.Property(x => x.EstimatedValue).HasColumnName("estimated_value").HasPrecision(19, 4).IsRequired();
            b.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(10).IsRequired();
            b.Property(x => x.IsSelected).HasColumnName("is_selected").IsRequired();
            b.Property(x => x.IsExecuted).HasColumnName("is_executed").IsRequired();
            b.Property(x => x.ExecutedOrderId).HasColumnName("executed_order_id");
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<RebalanceRun>()
                .WithMany()
                .HasForeignKey(x => x.RunId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.RunId).HasDatabaseName("ix_rebalance_orders_run");
            b.HasIndex(x => new { x.RunId, x.Action }).HasDatabaseName("ix_rebalance_orders_run_action");
            b.HasIndex(x => x.Symbol).HasDatabaseName("ix_rebalance_orders_symbol");
        });

        // Rebalance Threshold Configuration
        modelBuilder.Entity<RebalanceThreshold>(b =>
        {
            b.ToTable("rebalance_thresholds");
            b.HasKey(x => x.ThresholdId);
            b.Property(x => x.ThresholdId).HasColumnName("threshold_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.AllocationTargetId).HasColumnName("allocation_target_id");
            b.Property(x => x.DriftThreshold).HasColumnName("drift_threshold").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.MinTriggerDays).HasColumnName("min_trigger_days");
            b.Property(x => x.IsEnabled).HasColumnName("is_enabled").IsRequired();
            b.Property(x => x.LastTriggeredAt).HasColumnName("last_triggered_at");
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<AllocationTarget>()
                .WithMany()
                .HasForeignKey(x => x.AllocationTargetId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_rebalance_thresholds_portfolio");
            b.HasIndex(x => new { x.PortfolioId, x.AllocationTargetId }).HasDatabaseName("ix_rebalance_thresholds_portfolio_target");
            b.HasIndex(x => x.IsEnabled).HasDatabaseName("ix_rebalance_thresholds_enabled");
        });

        // Rebalance Schedule Configuration
        modelBuilder.Entity<RebalanceSchedule>(b =>
        {
            b.ToTable("rebalance_schedules");
            b.HasKey(x => x.ScheduleId);
            b.Property(x => x.ScheduleId).HasColumnName("schedule_id");
            b.Property(x => x.PortfolioId).HasColumnName("portfolio_id").IsRequired();
            b.Property(x => x.AllocationPlanId).HasColumnName("allocation_plan_id").IsRequired();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
            b.Property(x => x.CronExpression).HasColumnName("cron_expression").HasMaxLength(100).IsRequired();
            b.Property(x => x.IsEnabled).HasColumnName("is_enabled").IsRequired();
            b.Property(x => x.LastRunAt).HasColumnName("last_run_at");
            b.Property(x => x.LastRunStatus).HasColumnName("last_run_status").HasMaxLength(50);
            b.Property(x => x.NextRunAt).HasColumnName("next_run_at");
            b.Property(x => x.TotalRuns).HasColumnName("total_runs").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(x => x.PortfolioId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne<AllocationPlan>()
                .WithMany()
                .HasForeignKey(x => x.AllocationPlanId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.PortfolioId).HasDatabaseName("ix_rebalance_schedules_portfolio");
            b.HasIndex(x => x.AllocationPlanId).HasDatabaseName("ix_rebalance_schedules_allocation_plan");
            b.HasIndex(x => x.IsEnabled).HasDatabaseName("ix_rebalance_schedules_enabled");
            b.HasIndex(x => x.NextRunAt).HasDatabaseName("ix_rebalance_schedules_next_run");
        });

        // ====================================================================
        // Phase 4: Enhanced Order Types & Settlement Configuration
        // ====================================================================

        // Order Amendment Configuration
        modelBuilder.Entity<OrderAmendment>(b =>
        {
            b.ToTable("order_amendments");
            b.HasKey(x => x.AmendmentId);
            b.Property(x => x.AmendmentId).HasColumnName("amendment_id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.AmendmentType).HasColumnName("amendment_type").HasMaxLength(30).IsRequired();
            b.Property(x => x.OldQuantity).HasColumnName("old_quantity").HasPrecision(18, 6);
            b.Property(x => x.NewQuantity).HasColumnName("new_quantity").HasPrecision(18, 6);
            b.Property(x => x.OldLimitPrice).HasColumnName("old_limit_price").HasPrecision(18, 6);
            b.Property(x => x.NewLimitPrice).HasColumnName("new_limit_price").HasPrecision(18, 6);
            b.Property(x => x.OldStopPrice).HasColumnName("old_stop_price").HasPrecision(18, 6);
            b.Property(x => x.NewStopPrice).HasColumnName("new_stop_price").HasPrecision(18, 6);
            b.Property(x => x.OldTimeInForce).HasColumnName("old_time_in_force").HasMaxLength(10);
            b.Property(x => x.NewTimeInForce).HasColumnName("new_time_in_force").HasMaxLength(10);
            b.Property(x => x.OldTrailingStopPercent).HasColumnName("old_trailing_stop_percent").HasPrecision(5, 2);
            b.Property(x => x.NewTrailingStopPercent).HasColumnName("new_trailing_stop_percent").HasPrecision(5, 2);
            b.Property(x => x.Reason).HasColumnName("reason");
            b.Property(x => x.ChangedBy).HasColumnName("changed_by").IsRequired();
            b.Property(x => x.ChangedAt).HasColumnName("changed_at").IsRequired();

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_order_amendments_order_id");
            b.HasIndex(x => new { x.OrderId, x.ChangedAt }).HasDatabaseName("ix_order_amendments_order_time");
        });

        // Order Commission Configuration
        modelBuilder.Entity<OrderCommission>(b =>
        {
            b.ToTable("order_commissions");
            b.HasKey(x => x.CommissionId);
            b.Property(x => x.CommissionId).HasColumnName("commission_id");
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.ExecutionId).HasColumnName("execution_id");
            b.Property(x => x.CommissionType).HasColumnName("commission_type").HasMaxLength(30).IsRequired();
            b.Property(x => x.Amount).HasColumnName("amount").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.Description).HasColumnName("description");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<Execution>()
                .WithMany()
                .HasForeignKey(x => x.ExecutionId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_order_commissions_order_id");
            b.HasIndex(x => x.ExecutionId).HasDatabaseName("ix_order_commissions_execution_id");
        });

        // Settlement Batch Configuration
        modelBuilder.Entity<SettlementBatch>(b =>
        {
            b.ToTable("settlement_batches");
            b.HasKey(x => x.BatchId);
            b.Property(x => x.BatchId).HasColumnName("batch_id");
            b.Property(x => x.BatchType).HasColumnName("batch_type").HasMaxLength(30).IsRequired();
            b.Property(x => x.SettlementDate).HasColumnName("settlement_date").IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.TotalSettlementAmount).HasColumnName("total_settlement_amount").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.TotalItems).HasColumnName("total_items").IsRequired();
            b.Property(x => x.SettledItems).HasColumnName("settled_items").IsRequired();
            b.Property(x => x.FailedItems).HasColumnName("failed_items").IsRequired();
            b.Property(x => x.Notes).HasColumnName("notes");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.SettledAt).HasColumnName("settled_at");
            b.Property(x => x.ProcessedBy).HasColumnName("processed_by").HasMaxLength(100);
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

            b.HasIndex(x => x.SettlementDate).HasDatabaseName("ix_settlement_batches_date");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_settlement_batches_status");
            b.HasIndex(x => new { x.SettlementDate, x.Status }).HasDatabaseName("ix_settlement_batches_date_status");
        });

        // Settlement Batch Item Configuration
        modelBuilder.Entity<SettlementBatchItem>(b =>
        {
            b.ToTable("settlement_batch_items");
            b.HasKey(x => x.ItemId);
            b.Property(x => x.ItemId).HasColumnName("item_id");
            b.Property(x => x.BatchId).HasColumnName("batch_id").IsRequired();
            b.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
            b.Property(x => x.SettlementAmount).HasColumnName("settlement_amount").HasPrecision(19, 6).IsRequired();
            b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).IsRequired();
            b.Property(x => x.Direction).HasColumnName("direction").HasMaxLength(10).IsRequired();
            b.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            b.Property(x => x.FailureReason).HasColumnName("failure_reason");
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.SettledAt).HasColumnName("settled_at");

            b.HasOne<SettlementBatch>()
                .WithMany()
                .HasForeignKey(x => x.BatchId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(x => x.BatchId).HasDatabaseName("ix_settlement_batch_items_batch_id");
            b.HasIndex(x => x.OrderId).HasDatabaseName("ix_settlement_batch_items_order_id");
            b.HasIndex(x => x.Status).HasDatabaseName("ix_settlement_batch_items_status");
            b.HasIndex(x => new { x.BatchId, x.Status }).HasDatabaseName("ix_settlement_batch_items_batch_status");
        });

        // ParentOrderId index for child order lookups (Phase 4: Stop Orders)
        modelBuilder.Entity<Order>().HasIndex(x => x.ParentOrderId).HasDatabaseName("ix_orders_parent_order_id");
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

// Phase 3.3: Divestment & Asset Liquidation Management Entities
internal sealed class LiquidationPlan
{
    public Guid PlanId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LiquidationType { get; set; } = string.Empty; // "FULL_DIVESTMENT", "PARTIAL_DIVESTMENT", "REBALANCING"
    public string Status { get; set; } = "DRAFT"; // "DRAFT", "SUBMITTED", "APPROVED", "EXECUTING", "COMPLETED", "CANCELLED", "FAILED"
    public decimal? TargetPercentage { get; set; } // Percentage of portfolio to liquidate
    public decimal? TargetAmount { get; set; } // Absolute amount to liquidate
    public string Currency { get; set; } = "USD";
    public DateTimeOffset? TargetCompletionDate { get; set; }
    public string TaxLotStrategy { get; set; } = "FIFO"; // "FIFO", "LIFO", "HIGHEST_COST", "SPECIFIC_IDENTIFICATION"
    public bool AllowPartialExecution { get; set; } = true;
    public string? ComplianceStatus { get; set; } // "PENDING", "APPROVED", "REJECTED"
    public string? ComplianceNotes { get; set; }
    public decimal? TotalTargetValue { get; set; }
    public decimal ExecutedValue { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}

internal sealed class LiquidationTask
{
    public Guid TaskId { get; set; }
    public Guid PlanId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public decimal TargetQuantity { get; set; }
    public decimal ExecutedQuantity { get; set; }
    public decimal? TargetPrice { get; set; }
    public string Status { get; set; } = "PENDING"; // "PENDING", "GENERATING_ORDERS", "ORDERS_CREATED", "EXECUTING", "COMPLETED", "FAILED"
    public string? OrderBatchId { get; set; }
    public int GeneratedOrderCount { get; set; }
    public int CompletedOrderCount { get; set; }
    public decimal? AverageExecutionPrice { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}

internal sealed class TaxLot
{
    public Guid LotId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal CostBasis { get; set; }
    public decimal CostPerUnit { get; set; }
    public DateTimeOffset PurchaseDate { get; set; }
    public DateTimeOffset SettlementDate { get; set; }
    public string? SourceExecutionId { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}

internal sealed class TaxLotAssignment
{
    public Guid AssignmentId { get; set; }
    public Guid LotId { get; set; }
    public Guid? TaskId { get; set; }
    public Guid? OrderId { get; set; }
    public decimal AssignedQuantity { get; set; }
    public DateTimeOffset AssignedAt { get; set; }
    public string AssignedBy { get; set; } = string.Empty;
    public bool IsReleased { get; set; } = false;
    public DateTimeOffset? ReleasedAt { get; set; }
    public string? ReleaseReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class Order
{
    public Guid OrderId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Side { get; set; } = "Buy";
    public string Symbol { get; set; } = string.Empty;
    public string AssetClass { get; set; } = "Stock";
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

    // Phase 4: Time-in-Force (Day, GTC, IOC, FOK)
    public string? TimeInForce { get; set; }

    // Phase 4: Stop Orders & Trailing Stops
    public decimal? StopPrice { get; set; }
    public decimal? TrailingStopPercent { get; set; }
    public bool StopTriggered { get; set; }
    public DateTimeOffset? StopTriggeredAt { get; set; }
    public string? OriginalOrderType { get; set; } // Preserves original type when stop triggers

    // Phase 4: Settlement Date
    public DateOnly? SettlementDate { get; set; }

    // Phase 4: Commission Tracking
    public decimal? CommissionAmount { get; set; }
    public string? CommissionCurrency { get; set; }

    // Phase 4: Parent/Child order linking for stop orders
    public Guid? ParentOrderId { get; set; }
    public Guid? TriggeredByStopOrderId { get; set; }
}

// Phase 4: Order Amendment Tracking
internal sealed class OrderAmendment
{
    public Guid AmendmentId { get; set; }
    public Guid OrderId { get; set; }
    public string AmendmentType { get; set; } = string.Empty; // "QUANTITY", "LIMIT_PRICE", "STOP_PRICE", "TIF", "TRAILING_STOP"
    public decimal? OldQuantity { get; set; }
    public decimal? NewQuantity { get; set; }
    public decimal? OldLimitPrice { get; set; }
    public decimal? NewLimitPrice { get; set; }
    public decimal? OldStopPrice { get; set; }
    public decimal? NewStopPrice { get; set; }
    public string? OldTimeInForce { get; set; }
    public string? NewTimeInForce { get; set; }
    public decimal? OldTrailingStopPercent { get; set; }
    public decimal? NewTrailingStopPercent { get; set; }
    public string? Reason { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
}

// Phase 4: Commission Tracking
internal sealed class OrderCommission
{
    public Guid CommissionId { get; set; }
    public Guid OrderId { get; set; }
    public Guid? ExecutionId { get; set; }
    public string CommissionType { get; set; } = string.Empty; // "BROKER", "EXCHANGE", "TAX", "FEE"
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

// Phase 4: Settlement Batches
internal sealed class SettlementBatch
{
    public Guid BatchId { get; set; }
    public string BatchType { get; set; } = string.Empty; // "DAILY_NETTING", "TRADE_FOR_TRADE"
    public DateOnly SettlementDate { get; set; }
    public string Status { get; set; } = "PENDING"; // "PENDING", "SETTLED", "FAILED", "PARTIALLY_SETTLED"
    public string Currency { get; set; } = "USD";
    public decimal TotalSettlementAmount { get; set; }
    public int TotalItems { get; set; }
    public int SettledItems { get; set; }
    public int FailedItems { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
    public string? ProcessedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class SettlementBatchItem
{
    public Guid ItemId { get; set; }
    public Guid BatchId { get; set; }
    public Guid OrderId { get; set; }
    public decimal SettlementAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Direction { get; set; } = string.Empty; // "RECEIVE", "PAY"
    public string Status { get; set; } = "PENDING"; // "PENDING", "SETTLED", "FAILED"
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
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
    public string AssetClass { get; set; } = "Stock";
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

internal sealed class PortfolioMoneyFlow
{
    public Guid EntryId { get; set; }
    public Guid PortfolioId { get; set; }
    public string FundId { get; set; } = string.Empty;
    public string EntryType { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTimeOffset OccurredAt { get; set; }
    public string? Source { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public Guid? SourceOrderId { get; set; }
    public Guid? SourceExecutionId { get; set; }
    public bool IsSystemGenerated { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class AllocationPlan
{
    public Guid PlanId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTimeOffset? TargetDate { get; set; }
    public decimal? CurrentDeviation { get; set; }
    public decimal TotalTargetPercentage { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class AllocationTarget
{
    public Guid TargetId { get; set; }
    public Guid PlanId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Symbol { get; set; }
    public decimal TargetPercentage { get; set; }
    public decimal? MinPercentage { get; set; }
    public decimal? MaxPercentage { get; set; }
    public decimal? CurrentPercentage { get; set; }
    public decimal? Deviation { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class AllocationAnalysis
{
    public Guid AnalysisId { get; set; }
    public Guid PlanId { get; set; }
    public DateTimeOffset AnalysisDate { get; set; }
    public decimal TotalPortfolioValue { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal TotalDeviation { get; set; }
    public bool IsWithinTolerance { get; set; }
    public decimal ToleranceThreshold { get; set; } = 5.0m;
    public string? RecommendationsJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class FundCertificateType
{
    public Guid TypeId { get; set; }
    public string FundId { get; set; } = string.Empty;
    public string CertificateCode { get; set; } = string.Empty;
    public string CertificateName { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public decimal UnitNav { get; set; } = 1.0m;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class FundCertificateBalance
{
    public Guid BalanceId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid CertificateTypeId { get; set; }
    public decimal Quantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal PendingInQuantity { get; set; }
    public decimal PendingOutQuantity { get; set; }
    public DateOnly? LastValuationDate { get; set; }
    public decimal? LastValuationPrice { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class FundCertificateTransfer
{
    public Guid TransferId { get; set; }
    public string TransferType { get; set; } = string.Empty; // "ISSUANCE", "REDEMPTION", "INTERNAL_TRANSFER"
    public Guid CertificateTypeId { get; set; }
    public Guid? SourcePortfolioId { get; set; }
    public Guid? TargetPortfolioId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "DRAFT";
    public DateOnly TransferDate { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? SettledBy { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class FundCertificateTransferHistory
{
    public Guid HistoryId { get; set; }
    public Guid TransferId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public string? Note { get; set; }
    public string? Metadata { get; set; }
}

// Phase 3.2: Real-time Order Matching Status Tracking Entities
internal sealed class VenueConnection
{
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueType { get; set; } = string.Empty; // "MOCK", "REST", "FIX", "WEBSOCKET"
    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }
    public string? SecretKey { get; set; }
    public string? ApiVersion { get; set; }
    public bool IsActive { get; set; } = true;
    public string ConnectionStatus { get; set; } = "DISCONNECTED"; // "CONNECTED", "DISCONNECTED", "ERROR"
    public DateTimeOffset? LastConnectedAt { get; set; }
    public DateTimeOffset? LastErrorAt { get; set; }
    public string? LastErrorMessage { get; set; }
    public int RateLimitPerMinute { get; set; } = 60;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}

internal sealed class ExternalOrderMapping
{
    public Guid MappingId { get; set; }
    public Guid OrderId { get; set; }
    public Guid VenueId { get; set; }
    public string ExternalOrderId { get; set; } = string.Empty;
    public string? ExternalOrderReference { get; set; }
    public string StatusSyncStatus { get; set; } = "PENDING"; // "SYNCED", "PENDING", "FAILED"
    public DateTimeOffset? LastSyncedAt { get; set; }
    public string? LastSyncError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class OrderStatusUpdate
{
    public Guid UpdateId { get; set; }
    public Guid OrderId { get; set; }
    public string? ExternalOrderId { get; set; }
    public Guid? VenueId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ExternalStatus { get; set; }
    public string? StatusReason { get; set; }
    public decimal? FilledQuantity { get; set; }
    public decimal? RemainingQuantity { get; set; }
    public decimal? AveragePrice { get; set; }
    public string UpdateSource { get; set; } = string.Empty; // "VENUE", "MANUAL", "SYSTEM"
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public bool? ProcessedSuccessfully { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawUpdateData { get; set; } // JSON data
}

internal sealed class VenueAdapter
{
    public Guid AdapterId { get; set; }
    public Guid VenueId { get; set; }
    public string AdapterType { get; set; } = string.Empty;
    public string Configuration { get; set; } = "{}"; // JSON configuration
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class BulkOrderBatch
{
    public Guid BatchId { get; set; }
    public Guid PlanId { get; set; }
    public int TotalOrders { get; set; }
    public int CreatedOrders { get; set; }
    public int FailedOrders { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal? EstimatedProceeds { get; set; }
    public string Status { get; set; } = "PROCESSING"; // "PROCESSING", "COMPLETED", "FAILED"
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}

// Phase 3: Rebalancing Engine Entities
internal sealed class RebalanceRun
{
    public Guid RunId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid AllocationPlanId { get; set; }
    public string TriggerType { get; set; } = "Manual"; // "Manual", "ThresholdDrift", "Scheduled", "AllocationPlanActivated"
    public string Status { get; set; } = "Draft"; // "Draft", "Analyzing", "RecommendationsReady", "Approved", "Executing", "Completed", "Cancelled", "Failed"
    public decimal? TotalDeviationBefore { get; set; }
    public decimal? TotalDeviationAfter { get; set; }
    public decimal TotalPortfolioValue { get; set; }
    public string Currency { get; set; } = "USD";
    public int TotalOrders { get; set; }
    public int BuyOrders { get; set; }
    public int SellOrders { get; set; }
    public decimal EstimatedTurnover { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal ToleranceThreshold { get; set; } = 5.0m;
    public bool IsWithinTolerance { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class RebalanceOrder
{
    public Guid OrderId { get; set; }
    public Guid RunId { get; set; }
    public Guid? TargetId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Symbol { get; set; }
    public string Action { get; set; } = "Hold"; // "Buy", "Sell", "Hold", "Switch"
    public decimal CurrentPercentage { get; set; }
    public decimal TargetPercentage { get; set; }
    public decimal Deviation { get; set; }
    public decimal CurrentValue { get; set; }
    public decimal TargetValue { get; set; }
    public decimal EstimatedQuantity { get; set; }
    public decimal? EstimatedPrice { get; set; }
    public decimal EstimatedValue { get; set; }
    public string Priority { get; set; } = "Medium"; // "Critical", "High", "Medium", "Low"
    public bool IsSelected { get; set; }
    public bool IsExecuted { get; set; }
    public Guid? ExecutedOrderId { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

internal sealed class RebalanceThreshold
{
    public Guid ThresholdId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid? AllocationTargetId { get; set; }
    public decimal DriftThreshold { get; set; }
    public int? MinTriggerDays { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset? LastTriggeredAt { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class RebalanceSchedule
{
    public Guid ScheduleId { get; set; }
    public Guid PortfolioId { get; set; }
    public Guid AllocationPlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CronExpression { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset? LastRunAt { get; set; }
    public string? LastRunStatus { get; set; }
    public DateTimeOffset? NextRunAt { get; set; }
    public int TotalRuns { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
