using System.Security.Cryptography;
using Dapper;
using FundBalanceService.Api;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Options;
using FundBalanceService.Api.Services;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class DapperFundReadRepository : IFundReadRepository
{
    private sealed class WalletAggregateRow
    {
        public decimal TotalCredited { get; set; }
        public DateTime? LastTransactionAtUtc { get; set; }
    }

    private sealed class CertificatePositionRow
    {
        public Guid InvestorId { get; set; }
        public string FundId { get; set; } = "";
        public decimal UnitsBalance { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public decimal TotalFundUnits { get; set; }
    }

    private sealed class NavReportArtifactRow
    {
        public string Format { get; set; } = default!;
        public string ContentType { get; set; } = default!;
        public byte[]? FileBytes { get; set; }
        public string? PreviewJson { get; set; }
    }

    private sealed class NavReportMasterRow
    {
        public Guid Id { get; set; }
        public string FundId { get; set; } = default!;
        public string FundName { get; set; } = default!;
        public DateTime ValuationDate { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string Format { get; set; } = "bundle";
        public string Status { get; set; } = "Draft";
        public string? Title { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public Guid? PublishedBy { get; set; }
        public byte[]? FileBytes { get; set; }
        public string? ContentType { get; set; }
    }

    private sealed class ManagedReportRow
    {
        public Guid Id { get; set; }
        public string ReportType { get; set; } = default!;
        public string Title { get; set; } = default!;
        public string? Summary { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string Status { get; set; } = "Draft";
        public DateTime? PublishedAtUtc { get; set; }
        public Guid? PublishedBy { get; set; }
        public int AttachmentCount { get; set; }
        public int PreviewableAttachmentCount { get; set; }
    }

    private sealed class ManagedReportAttachmentRow
    {
        public Guid Id { get; set; }
        public Guid ReportId { get; set; }
        public string FileName { get; set; } = default!;
        public string ContentType { get; set; } = default!;
        public string Extension { get; set; } = default!;
        public long FileSize { get; set; }
        public byte[]? FileBytes { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly CertificateLedgerOptions _ledgerOptions;
    private readonly ITradingPortfolioMoneyFlowClient _tradingMoneyFlowClient;
    private readonly ICertificateRequestNotificationPublisher _certificateNotificationPublisher;
    private readonly INavReportNotificationPublisher _navReportNotificationPublisher;

    public DapperFundReadRepository(
        Func<NpgsqlConnection> connectionFactory,
        IOptions<CertificateLedgerOptions> ledgerOptions,
        ITradingPortfolioMoneyFlowClient tradingMoneyFlowClient,
        ICertificateRequestNotificationPublisher certificateNotificationPublisher,
        INavReportNotificationPublisher navReportNotificationPublisher)
    {
        _connectionFactory = connectionFactory;
        _ledgerOptions = ledgerOptions.Value;
        _tradingMoneyFlowClient = tradingMoneyFlowClient;
        _certificateNotificationPublisher = certificateNotificationPublisher;
        _navReportNotificationPublisher = navReportNotificationPublisher;
    }

    public static async Task InitializeSchemaAsync(Func<NpgsqlConnection> connectionFactory)
    {
        const string sql = """
            CREATE SCHEMA IF NOT EXISTS fund_balance;
            
            CREATE TABLE IF NOT EXISTS fund_balance.fund_admin_summaries (
                fund_id VARCHAR(50) PRIMARY KEY,
                name VARCHAR(255) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                nav NUMERIC(19,4) NOT NULL,
                nav_date DATE NULL,
                aum NUMERIC(19,4) NOT NULL,
                aum_change_1d NUMERIC(19,4) DEFAULT 0,
                cash_pct NUMERIC(5,2) DEFAULT 0,
                investor_count INT DEFAULT 0,
                status VARCHAR(50) DEFAULT 'Active'
            );

            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS is_deleted BOOLEAN NOT NULL DEFAULT FALSE;
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW();
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS created_by UUID NULL;
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS updated_at_utc TIMESTAMPTZ NULL;
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS updated_by UUID NULL;
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS deleted_at_utc TIMESTAMPTZ NULL;
            ALTER TABLE fund_balance.fund_admin_summaries
                ADD COLUMN IF NOT EXISTS deleted_by UUID NULL;

            CREATE TABLE IF NOT EXISTS fund_balance.fund_flows (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                fund_id VARCHAR(50) NOT NULL,
                fund_name VARCHAR(255) NOT NULL,
                type VARCHAR(50) NOT NULL,
                amount NUMERIC(19,4) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                investor_name VARCHAR(255) NULL,
                channel VARCHAR(100) NULL,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS fund_balance.investor_wallet_credits (
                transaction_id UUID PRIMARY KEY,
                investor_id UUID NOT NULL,
                amount NUMERIC(19,4) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                provider VARCHAR(50) NOT NULL,
                method VARCHAR(50) NOT NULL,
                note TEXT NULL,
                reference_id VARCHAR(200) NULL,
                idempotency_key VARCHAR(100) NULL,
                occurred_at_utc TIMESTAMPTZ NOT NULL,
                credited_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            ALTER TABLE fund_balance.investor_wallet_credits
                ADD COLUMN IF NOT EXISTS note TEXT NULL;
            ALTER TABLE fund_balance.investor_wallet_credits
                ADD COLUMN IF NOT EXISTS reference_id VARCHAR(200) NULL;
            ALTER TABLE fund_balance.investor_wallet_credits
                ADD COLUMN IF NOT EXISTS idempotency_key VARCHAR(100) NULL;

            CREATE UNIQUE INDEX IF NOT EXISTS ux_investor_wallet_credits_idempotency
                ON fund_balance.investor_wallet_credits (idempotency_key)
                WHERE idempotency_key IS NOT NULL;

            CREATE TABLE IF NOT EXISTS fund_balance.investor_wallet_balances (
                investor_id UUID NOT NULL,
                currency VARCHAR(10) NOT NULL,
                balance NUMERIC(19,4) NOT NULL DEFAULT 0,
                updated_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                PRIMARY KEY (investor_id, currency)
            );

            CREATE TABLE IF NOT EXISTS fund_balance.investor_certificate_positions (
                investor_id UUID NOT NULL,
                fund_id VARCHAR(100) NOT NULL,
                units_balance NUMERIC(19,6) NOT NULL DEFAULT 0,
                updated_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                PRIMARY KEY (investor_id, fund_id)
            );

            CREATE TABLE IF NOT EXISTS fund_balance.certificate_movements (
                movement_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                investor_id UUID NOT NULL,
                fund_id VARCHAR(100) NOT NULL,
                type VARCHAR(30) NOT NULL,
                units NUMERIC(19,6) NOT NULL,
                amount NUMERIC(19,4) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                reference_id VARCHAR(200) NULL,
                idempotency_key VARCHAR(100) NOT NULL,
                occurred_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ux_certificate_movements_idempotency
                ON fund_balance.certificate_movements (idempotency_key);

            CREATE INDEX IF NOT EXISTS ix_certificate_positions_investor_fund
                ON fund_balance.investor_certificate_positions (investor_id, fund_id);

            CREATE INDEX IF NOT EXISTS ix_certificate_movements_investor_fund_occurred
                ON fund_balance.certificate_movements (investor_id, fund_id, occurred_at_utc DESC);

            CREATE TABLE IF NOT EXISTS fund_balance.certificate_requests (
                request_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                investor_id UUID NOT NULL,
                fund_id VARCHAR(100) NOT NULL,
                type VARCHAR(30) NOT NULL,
                units NUMERIC(19,6) NOT NULL,
                amount NUMERIC(19,4) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                status VARCHAR(30) NOT NULL,
                submitted_by UUID NOT NULL,
                reviewed_by UUID NULL,
                executed_movement_id UUID NULL,
                note VARCHAR(1000) NULL,
                idempotency_key VARCHAR(100) NOT NULL,
                created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                reviewed_at_utc TIMESTAMPTZ NULL,
                executed_at_utc TIMESTAMPTZ NULL
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ux_certificate_requests_idempotency
                ON fund_balance.certificate_requests (idempotency_key);

            CREATE INDEX IF NOT EXISTS ix_certificate_requests_status_created
                ON fund_balance.certificate_requests (status, created_at_utc DESC);

            CREATE INDEX IF NOT EXISTS ix_certificate_requests_investor_fund
                ON fund_balance.certificate_requests (investor_id, fund_id);

            ALTER TABLE fund_balance.certificate_requests
                ADD COLUMN IF NOT EXISTS reference_id VARCHAR(200) NULL;

            CREATE TABLE IF NOT EXISTS fund_balance.nav_reports (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                fund_id VARCHAR(50) NOT NULL,
                fund_name VARCHAR(255) NOT NULL,
                valuation_date DATE NOT NULL,
                from_date DATE,
                to_date DATE,
                format VARCHAR(10) NOT NULL DEFAULT 'html',
                status VARCHAR(20) NOT NULL DEFAULT 'Draft',
                title VARCHAR(500),
                file_bytes BYTEA,
                content_type VARCHAR(100),
                published_at_utc TIMESTAMPTZ,
                published_by UUID,
                created_by UUID,
                created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                updated_at_utc TIMESTAMPTZ
            );

            CREATE INDEX IF NOT EXISTS ix_nav_reports_fund_date
                ON fund_balance.nav_reports (fund_id, valuation_date DESC, status);
            CREATE INDEX IF NOT EXISTS ix_nav_reports_published
                ON fund_balance.nav_reports (fund_id, status) WHERE status = 'Published';

            CREATE TABLE IF NOT EXISTS fund_balance.nav_report_artifacts (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                report_id UUID NOT NULL REFERENCES fund_balance.nav_reports(id) ON DELETE CASCADE,
                format VARCHAR(10) NOT NULL,
                content_type VARCHAR(100) NOT NULL,
                file_bytes BYTEA NULL,
                preview_json TEXT NULL,
                created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ux_nav_report_artifacts_report_format
                ON fund_balance.nav_report_artifacts (report_id, format);

            CREATE TABLE IF NOT EXISTS fund_balance.managed_reports (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                report_type VARCHAR(100) NOT NULL DEFAULT 'General',
                title VARCHAR(255) NOT NULL,
                summary TEXT NULL,
                status VARCHAR(20) NOT NULL DEFAULT 'Draft',
                published_at_utc TIMESTAMPTZ NULL,
                published_by UUID NULL,
                created_by UUID NOT NULL,
                created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                updated_at_utc TIMESTAMPTZ NULL
            );

            ALTER TABLE fund_balance.managed_reports
                ADD COLUMN IF NOT EXISTS report_type VARCHAR(100) NOT NULL DEFAULT 'General';
            ALTER TABLE fund_balance.managed_reports
                ADD COLUMN IF NOT EXISTS status VARCHAR(20) NOT NULL DEFAULT 'Draft';
            ALTER TABLE fund_balance.managed_reports
                ADD COLUMN IF NOT EXISTS published_at_utc TIMESTAMPTZ NULL;
            ALTER TABLE fund_balance.managed_reports
                ADD COLUMN IF NOT EXISTS published_by UUID NULL;

            CREATE TABLE IF NOT EXISTS fund_balance.managed_report_attachments (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                report_id UUID NOT NULL REFERENCES fund_balance.managed_reports(id) ON DELETE CASCADE,
                file_name VARCHAR(255) NOT NULL,
                content_type VARCHAR(150) NOT NULL,
                extension VARCHAR(10) NOT NULL,
                file_size BIGINT NOT NULL,
                file_bytes BYTEA NOT NULL,
                created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE INDEX IF NOT EXISTS ix_managed_reports_created
                ON fund_balance.managed_reports (created_at_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_managed_reports_status_created
                ON fund_balance.managed_reports (status, created_at_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_managed_reports_type_created
                ON fund_balance.managed_reports (report_type, created_at_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_managed_report_attachments_report
                ON fund_balance.managed_report_attachments (report_id, created_at_utc DESC);
            """;

        await using var connection = connectionFactory();
        await connection.ExecuteAsync(sql);
    }

    /// <summary>
    /// Latest completed NAV run per fund plus prior calendar day's net assets (for 1d % change).
    /// </summary>
    private const string NavOverlayCtes = """
        WITH latest_nav AS (
            SELECT DISTINCT ON (fund_id)
                fund_id,
                total_assets,
                (total_assets - total_liabilities) AS net_assets,
                nav_per_share,
                calculation_date,
                calculated_at_utc
            FROM fund_balance.nav_calculation_runs
            WHERE lower(trim(coalesce(status, ''))) = 'completed'
            ORDER BY fund_id, calculation_date DESC, calculated_at_utc DESC
        ),
        prior_nav AS (
            SELECT DISTINCT ON (n.fund_id)
                n.fund_id,
                n.total_assets AS prior_total_assets,
                (n.total_assets - n.total_liabilities) AS prior_net
            FROM fund_balance.nav_calculation_runs n
            INNER JOIN latest_nav ln ON ln.fund_id = n.fund_id
            WHERE lower(trim(coalesce(n.status, ''))) = 'completed'
              AND n.calculation_date::date < ln.calculation_date::date
            ORDER BY n.fund_id, n.calculation_date DESC, n.calculated_at_utc DESC
        )
        """;

    private const string FundSummarySelectFromSummariesSql = """
        select
            fund_id      as FundId,
            name         as Name,
            currency     as Currency,
            nav          as Nav,
            (coalesce(nav_date, current_date)::timestamp at time zone 'UTC') as NavDate,
            aum          as Aum,
            aum_change_1d as AumChange1d,
            cash_pct     as CashPercentage,
            investor_count as InvestorCount,
            lower(status) as Status
        from fund_balance.fund_admin_summaries
        where is_deleted = false
        order by fund_id
        """;

    public async Task<IReadOnlyList<FundSummaryDto>> GetFundSummariesAsync(CancellationToken cancellationToken)
    {
        const string sql = NavOverlayCtes + """
            select
                f.fund_id      as FundId,
                f.name         as Name,
                f.currency     as Currency,
                coalesce(ln.nav_per_share, f.nav) as Nav,
                coalesce(
                    ln.calculation_date,
                    (f.nav_date::timestamp at time zone 'UTC'),
                    (current_date::timestamp at time zone 'UTC')
                ) as NavDate,
                coalesce(ln.total_assets, f.aum) as Aum,
                case
                    when ln.fund_id is not null and p.prior_total_assets is not null and p.prior_total_assets > 0
                        then ((ln.total_assets - p.prior_total_assets) / p.prior_total_assets) * 100.0
                    when ln.fund_id is not null then null
                    else f.aum_change_1d
                end as AumChange1d,
                f.cash_pct     as CashPercentage,
                f.investor_count as InvestorCount,
                lower(f.status) as Status
            from fund_balance.fund_admin_summaries f
            left join latest_nav ln on ln.fund_id = f.fund_id
            left join prior_nav p on p.fund_id = f.fund_id
            where f.is_deleted = false
            order by f.fund_id
            """;

        await using var connection = _connectionFactory();
        try
        {
            var rows = await connection.QueryAsync<FundSummaryDto>(
                new CommandDefinition(sql, cancellationToken: cancellationToken));
            return rows.ToList();
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            var rows = await connection.QueryAsync<FundSummaryDto>(
                new CommandDefinition(FundSummarySelectFromSummariesSql, cancellationToken: cancellationToken));
            return rows.ToList();
        }
    }

    public async Task<FundDetailsDto?> GetFundByIdAsync(string fundId, bool includeDeleted, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        return await GetFundByIdInternalAsync(connection, null, fundId, includeDeleted, cancellationToken);
    }

    public async Task<FundDetailsDto> CreateFundAsync(CreateFundRequestDto request, Guid actorId, CancellationToken cancellationToken)
    {
        var normalizedFundId = NormalizeFundId(request.FundId);
        var normalizedName = NormalizeFundName(request.Name);
        var normalizedCurrency = NormalizeCurrency(request.Currency);
        var normalizedStatus = NormalizeStatus(request.Status);
        var nav = request.Nav ?? 0m;
        var navDate = request.NavDate?.UtcDateTime.Date ?? DateTime.UtcNow.Date;
        var aum = request.Aum ?? 0m;
        var aumChange1d = request.AumChange1d ?? 0m;
        var cashPercentage = request.CashPercentage ?? 0m;
        var investorCount = request.InvestorCount ?? 0;

        if (nav < 0 || aum < 0 || aumChange1d < 0 || cashPercentage < 0 || investorCount < 0)
        {
            throw new InvalidOperationException("Fund numeric fields cannot be negative.");
        }

        const string insertSql = """
            insert into fund_balance.fund_admin_summaries (
                fund_id, name, currency, nav, nav_date, aum, aum_change_1d, cash_pct, investor_count, status,
                is_deleted, created_at_utc, created_by, updated_at_utc, updated_by, deleted_at_utc, deleted_by
            ) values (
                @fundId, @name, @currency, @nav, @navDate, @aum, @aumChange1d, @cashPct, @investorCount, @status,
                false, now(), @actorId, now(), @actorId, null, null
            );
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException($"Fund '{normalizedFundId}' already exists.");
        }

        await connection.ExecuteAsync(new CommandDefinition(
            insertSql,
            new
            {
                fundId = normalizedFundId,
                name = normalizedName,
                currency = normalizedCurrency,
                nav,
                navDate,
                aum,
                aumChange1d,
                cashPct = cashPercentage,
                investorCount,
                status = normalizedStatus,
                actorId
            },
            tx,
            cancellationToken: cancellationToken));

        var created = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return created ?? throw new InvalidOperationException("Created fund could not be loaded.");
    }

    public async Task<FundDetailsDto?> UpdateFundAsync(string fundId, UpdateFundRequestDto request, Guid actorId, CancellationToken cancellationToken)
    {
        var normalizedFundId = NormalizeFundId(fundId);
        var normalizedName = string.IsNullOrWhiteSpace(request.Name) ? null : NormalizeFundName(request.Name);
        var normalizedCurrency = string.IsNullOrWhiteSpace(request.Currency) ? null : NormalizeCurrency(request.Currency);
        var normalizedStatus = string.IsNullOrWhiteSpace(request.Status) ? null : NormalizeStatus(request.Status);

        if (request.Nav is < 0 ||
            request.Aum is < 0 ||
            request.AumChange1d is < 0 ||
            request.CashPercentage is < 0 ||
            request.InvestorCount is < 0)
        {
            throw new InvalidOperationException("Fund numeric fields cannot be negative.");
        }

        const string updateSql = """
            update fund_balance.fund_admin_summaries
            set
                name = coalesce(@name, name),
                currency = coalesce(@currency, currency),
                nav = coalesce(@nav, nav),
                nav_date = coalesce(@navDate, nav_date),
                aum = coalesce(@aum, aum),
                aum_change_1d = coalesce(@aumChange1d, aum_change_1d),
                cash_pct = coalesce(@cashPct, cash_pct),
                investor_count = coalesce(@investorCount, investor_count),
                status = coalesce(@status, status),
                updated_at_utc = now(),
                updated_by = @actorId
            where fund_id = @fundId and is_deleted = false;
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        if (existing is null)
        {
            await tx.RollbackAsync(cancellationToken);
            return null;
        }

        if (existing.IsDeleted)
        {
            throw new InvalidOperationException("Deleted funds cannot be updated.");
        }

        await connection.ExecuteAsync(new CommandDefinition(
            updateSql,
            new
            {
                fundId = normalizedFundId,
                name = normalizedName,
                currency = normalizedCurrency,
                nav = request.Nav,
                navDate = request.NavDate?.UtcDateTime.Date,
                aum = request.Aum,
                aumChange1d = request.AumChange1d,
                cashPct = request.CashPercentage,
                investorCount = request.InvestorCount,
                status = normalizedStatus,
                actorId
            },
            tx,
            cancellationToken: cancellationToken));

        var updated = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return updated;
    }

    public async Task<FundDetailsDto?> SoftDeleteFundAsync(string fundId, Guid actorId, CancellationToken cancellationToken)
    {
        var normalizedFundId = NormalizeFundId(fundId);
        const string softDeleteSql = """
            update fund_balance.fund_admin_summaries
            set
                is_deleted = true,
                status = 'closed',
                deleted_at_utc = now(),
                deleted_by = @actorId,
                updated_at_utc = now(),
                updated_by = @actorId
            where fund_id = @fundId and is_deleted = false;
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        if (existing is null)
        {
            await tx.RollbackAsync(cancellationToken);
            return null;
        }

        if (!existing.IsDeleted)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                softDeleteSql,
                new { fundId = normalizedFundId, actorId },
                tx,
                cancellationToken: cancellationToken));
        }

        var deleted = await GetFundByIdInternalAsync(connection, tx, normalizedFundId, true, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return deleted;
    }

    public async Task<NetFlowsOverviewDto> GetNetFlowsOverviewAsync(DateOnly asOf, CancellationToken cancellationToken)
    {
        const string sql = """
            select
                date_trunc('day', @asOf::timestamptz) as AsOfDate,
                coalesce(sum(case when created_at::date = @asOf and type = 'subscription' then amount end), 0)
                - coalesce(sum(case when created_at::date = @asOf and type = 'redemption' then amount end), 0) as TodayNetFlow,
                coalesce(sum(case when created_at::date between @asOf - interval '6 day' and @asOf and type = 'subscription' then amount end), 0)
                - coalesce(sum(case when created_at::date between @asOf - interval '6 day' and @asOf and type = 'redemption' then amount end), 0) as Last7DaysNetFlow,
                coalesce(sum(case when created_at::date = @asOf and type = 'subscription' then amount end), 0) as TotalSubscriptionsToday,
                coalesce(sum(case when created_at::date = @asOf and type = 'redemption' then amount end), 0) as TotalRedemptionsToday
            from fund_balance.fund_flows
            """;

        await using var connection = _connectionFactory();
        var result = await connection.QuerySingleAsync<NetFlowsOverviewDto>(
            new CommandDefinition(sql, new { asOf = asOf.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }, cancellationToken: cancellationToken));

        return result;
    }

    public async Task<IReadOnlyList<FundFlowEntryDto>> GetFundFlowsAsync(FundFlowsQuery query, CancellationToken cancellationToken)
    {
        // Basic filtered query; can be tuned and extended later.
        const string sql = """
            select
                id          as Id,
                fund_id     as FundId,
                fund_name   as FundName,
                type        as Type,
                amount      as Amount,
                currency    as Currency,
                investor_name as InvestorName,
                channel     as Channel,
                created_at  as CreatedAt
            from fund_balance.fund_flows
            where (@fromDate is null or created_at::date >= @fromDate)
              and (@toDate   is null or created_at::date <= @toDate)
              and (@fundId   is null or fund_id = @fundId)
              and (@txnType  is null or type = @txnType)
              and (@channel  is null or channel = @channel)
            order by created_at desc
            limit @limit offset @offset
            """;

        var fromDate = query.FromDate;
        var toDate = query.ToDate;
        var limit = Math.Clamp(query.PageSize, 1, 1000);
        var offset = Math.Max(0, (query.Page - 1) * limit);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<FundFlowEntryDto>(
            new CommandDefinition(
                sql,
                new
                {
                    fromDate = fromDate,
                    toDate = toDate,
                    fundId = query.FundId,
                    txnType = query.TransactionType,
                    channel = query.Channel,
                    limit,
                    offset
                },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<InvestorWalletSummaryDto> GetInvestorWalletSummaryAsync(Guid investorId, CancellationToken cancellationToken)
    {
        const string balancesSql = """
            select
                currency      as Currency,
                balance       as Balance,
                updated_at_utc as UpdatedAtUtc
            from fund_balance.investor_wallet_balances
            where investor_id = @investorId
            order by currency asc
            """;

        const string aggregateSql = """
            select
                coalesce(sum(amount), 0) as TotalCredited,
                max(credited_at_utc) as LastTransactionAtUtc
            from fund_balance.investor_wallet_credits
            where investor_id = @investorId
            """;

        await using var connection = _connectionFactory();

        var balances = (await connection.QueryAsync<InvestorWalletBalanceItemDto>(
            new CommandDefinition(balancesSql, new { investorId }, cancellationToken: cancellationToken)))
            .ToList();

        var aggregate = await connection.QuerySingleAsync<WalletAggregateRow>(
            new CommandDefinition(aggregateSql, new { investorId }, cancellationToken: cancellationToken));

        return new InvestorWalletSummaryDto
        {
            InvestorId = investorId,
            TotalBalance = balances.Sum(x => x.Balance),
            TotalCredited = aggregate.TotalCredited,
            LastTransactionAtUtc = aggregate.LastTransactionAtUtc,
            Balances = balances
        };
    }

    public async Task<InvestorWalletTransactionsResponseDto> GetInvestorWalletTransactionsAsync(
        Guid investorId,
        InvestorWalletTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        const string countSql = """
            select count(*)
            from fund_balance.investor_wallet_credits
            where investor_id = @investorId
              and (@fromDate::timestamptz is null or occurred_at_utc >= @fromDate::timestamptz)
              and (@toDate::timestamptz is null or occurred_at_utc < (@toDate::timestamptz + interval '1 day'))
              and (@currency::text is null or currency = @currency::text)
            """;

        const string rowsSql = """
            select
                transaction_id as TransactionId,
                investor_id as InvestorId,
                amount as Amount,
                currency as Currency,
                provider as Provider,
                method as Method,
                note as Note,
                reference_id as ReferenceId,
                occurred_at_utc as OccurredAtUtc,
                credited_at_utc as CreditedAtUtc
            from fund_balance.investor_wallet_credits
            where investor_id = @investorId
              and (@fromDate::timestamptz is null or occurred_at_utc >= @fromDate::timestamptz)
              and (@toDate::timestamptz is null or occurred_at_utc < (@toDate::timestamptz + interval '1 day'))
              and (@currency::text is null or currency = @currency::text)
            order by credited_at_utc desc, transaction_id desc
            limit @limit offset @offset
            """;

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var offset = (page - 1) * pageSize;
        var fromDate = query.FromDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toDate = query.ToDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var currency = string.IsNullOrWhiteSpace(query.Currency) ? null : query.Currency.Trim().ToUpperInvariant();

        await using var connection = _connectionFactory();
        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                countSql,
                new { investorId, fromDate, toDate, currency },
                cancellationToken: cancellationToken));

        var rows = (await connection.QueryAsync<InvestorWalletTransactionDto>(
            new CommandDefinition(
                rowsSql,
                new { investorId, fromDate, toDate, currency, limit = pageSize, offset },
                cancellationToken: cancellationToken)))
            .ToList();

        return new InvestorWalletTransactionsResponseDto
        {
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = rows
        };
    }

    public async Task<IReadOnlyList<InvestorWalletTransactionDto>> GetInvestorWalletTransactionsExportAsync(
        Guid investorId,
        InvestorWalletTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        const string rowsSql = """
            select
                transaction_id as TransactionId,
                investor_id as InvestorId,
                amount as Amount,
                currency as Currency,
                provider as Provider,
                method as Method,
                note as Note,
                reference_id as ReferenceId,
                occurred_at_utc as OccurredAtUtc,
                credited_at_utc as CreditedAtUtc
            from fund_balance.investor_wallet_credits
            where investor_id = @investorId
              and (@fromDate::timestamptz is null or occurred_at_utc >= @fromDate::timestamptz)
              and (@toDate::timestamptz is null or occurred_at_utc < (@toDate::timestamptz + interval '1 day'))
              and (@currency::text is null or currency = @currency::text)
            order by credited_at_utc desc, transaction_id desc
            """;

        var fromDate = query.FromDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toDate = query.ToDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var currency = string.IsNullOrWhiteSpace(query.Currency) ? null : query.Currency.Trim().ToUpperInvariant();

        await using var connection = _connectionFactory();
        var rows = (await connection.QueryAsync<InvestorWalletTransactionDto>(
            new CommandDefinition(
                rowsSql,
                new { investorId, fromDate, toDate, currency },
                cancellationToken: cancellationToken)))
            .ToList();

        return rows;
    }

    public async Task<InvestorWalletAdjustmentResponseDto> AdjustInvestorWalletAsync(
        Guid investorId,
        InvestorWalletAdjustmentRequestDto request,
        Guid adjustedBy,
        CancellationToken cancellationToken)
    {
        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? "VND"
            : request.Currency.Trim().ToUpperInvariant();
        var amount = Math.Abs(request.Amount);
        if (amount <= 0)
        {
            throw new InvalidOperationException("Adjustment amount must be greater than zero.");
        }

        var signedAmount = request.Direction == WalletAdjustmentDirection.Debit
            ? -amount
            : amount;
        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? Guid.NewGuid().ToString("N")
            : request.IdempotencyKey.Trim();
        var note = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        var provider = "AdminAdjustment";
        var method = request.Direction == WalletAdjustmentDirection.Debit ? "Debit" : "Credit";
        var referenceId = string.IsNullOrWhiteSpace(request.ReferenceId) ? null : request.ReferenceId.Trim();

        const string selectByIdempotencySql = """
            select
                transaction_id as TransactionId,
                investor_id as InvestorId,
                amount as Amount,
                currency as Currency,
                provider as Provider,
                method as Method,
                note as Note,
                reference_id as ReferenceId,
                occurred_at_utc as OccurredAtUtc,
                credited_at_utc as CreditedAtUtc
            from fund_balance.investor_wallet_credits
            where provider = 'AdminAdjustment'
              and method = @method
              and reference_id is not distinct from @referenceId
              and note is not distinct from @note
              and amount = @signedAmount
              and currency = @currency
              and investor_id = @investorId
              and idempotency_key = @idempotencyKey
            """;

        const string insertCreditSql = """
            insert into fund_balance.investor_wallet_credits (
                transaction_id, investor_id, amount, currency, provider, method, note, reference_id, occurred_at_utc, credited_at_utc, idempotency_key
            ) values (
                @transactionId, @investorId, @amount, @currency, @provider, @method, @note, @referenceId, now(), now(), @idempotencyKey
            );
            """;

        const string upsertBalanceSql = """
            insert into fund_balance.investor_wallet_balances (investor_id, currency, balance, updated_at_utc)
            values (@investorId, @currency, @amount, now())
            on conflict (investor_id, currency)
            do update set
                balance = fund_balance.investor_wallet_balances.balance + excluded.balance,
                updated_at_utc = now();
            """;

        const string insertFlowSql = """
            insert into fund_balance.fund_flows (
                fund_id, fund_name, type, amount, currency, investor_name, channel, created_at
            ) values (
                'WALLET',
                'Wallet Ledger',
                'adjustment',
                @amount,
                @currency,
                @investorId::text,
                'AdminAdjustment',
                now()
            );
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await connection.QuerySingleOrDefaultAsync<InvestorWalletTransactionDto>(
            new CommandDefinition(
                selectByIdempotencySql,
                new { investorId, amount = signedAmount, currency, provider, method, note, referenceId, idempotencyKey },
                tx,
                cancellationToken: cancellationToken));
        if (existing is not null)
        {
            await tx.CommitAsync(cancellationToken);
            var summary = await GetInvestorWalletSummaryAsync(investorId, cancellationToken);
            return new InvestorWalletAdjustmentResponseDto
            {
                Summary = summary,
                Transaction = existing
            };
        }

        var transactionId = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            insertCreditSql,
            new
            {
                transactionId,
                investorId,
                amount = signedAmount,
                currency,
                provider,
                method,
                note,
                referenceId,
                idempotencyKey
            },
            tx,
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            upsertBalanceSql,
            new
            {
                investorId,
                currency,
                amount = signedAmount
            },
            tx,
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            insertFlowSql,
            new
            {
                amount = Math.Abs(signedAmount),
                currency,
                investorId
            },
            tx,
            cancellationToken: cancellationToken));

        var created = await connection.QuerySingleAsync<InvestorWalletTransactionDto>(
            new CommandDefinition(
                """
                select
                    transaction_id as TransactionId,
                    investor_id as InvestorId,
                    amount as Amount,
                    currency as Currency,
                    provider as Provider,
                    method as Method,
                    note as Note,
                    occurred_at_utc as OccurredAtUtc,
                    credited_at_utc as CreditedAtUtc
                from fund_balance.investor_wallet_credits
                where transaction_id = @transactionId
                """,
                new { transactionId },
                tx,
                cancellationToken: cancellationToken));

        await tx.CommitAsync(cancellationToken);

        var updatedSummary = await GetInvestorWalletSummaryAsync(investorId, cancellationToken);
        return new InvestorWalletAdjustmentResponseDto
        {
            Summary = updatedSummary,
            Transaction = created
        };
    }

    public async Task<InvestorCertificatePositionDto> GetInvestorCertificatePositionAsync(
        Guid investorId,
        string fundId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            WITH fund_tot AS (
                SELECT COALESCE(SUM(units_balance), 0) AS total_units
                FROM fund_balance.investor_certificate_positions
                WHERE fund_id = @fundId
            )
            SELECT
                @investorId AS "InvestorId",
                @fundId AS "FundId",
                COALESCE(p.units_balance, 0) AS "UnitsBalance",
                COALESCE(p.updated_at_utc, NOW() AT TIME ZONE 'utc') AS "UpdatedAtUtc",
                ft.total_units AS "TotalFundUnits"
            FROM fund_tot ft
            LEFT JOIN fund_balance.investor_certificate_positions p
                ON p.investor_id = @investorId AND p.fund_id = @fundId
            """;

        await using var connection = _connectionFactory();
        var row = await connection.QuerySingleAsync<CertificatePositionRow>(
            new CommandDefinition(sql, new { investorId, fundId }, cancellationToken: cancellationToken));

        return ToPositionDto(row);
    }

    public async Task<IReadOnlyList<InvestorCertificatePositionDto>> GetInvestorCertificatePositionsAllFundsAsync(
        Guid investorId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            WITH fund_totals AS (
                SELECT
                    fund_id,
                    COALESCE(SUM(units_balance), 0) AS total_units
                FROM fund_balance.investor_certificate_positions
                GROUP BY fund_id
            )
            SELECT
                @investorId AS "InvestorId",
                f.fund_id AS "FundId",
                COALESCE(p.units_balance, 0) AS "UnitsBalance",
                COALESCE(p.updated_at_utc, NOW() AT TIME ZONE 'utc') AS "UpdatedAtUtc",
                COALESCE(ft.total_units, 0) AS "TotalFundUnits"
            FROM fund_balance.fund_admin_summaries f
            LEFT JOIN fund_balance.investor_certificate_positions p
                ON p.investor_id = @investorId AND p.fund_id = f.fund_id
            LEFT JOIN fund_totals ft
                ON ft.fund_id = f.fund_id
            WHERE f.is_deleted = false
            ORDER BY f.fund_id
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<CertificatePositionRow>(
            new CommandDefinition(sql, new { investorId }, cancellationToken: cancellationToken));
        return rows.Select(ToPositionDto).ToList();
    }

    public async Task<FundCapTableResponseDto> GetFundCertificateCapTableAsync(
        FundCapTableQuery query,
        CancellationToken cancellationToken)
    {
        var fundId = string.IsNullOrWhiteSpace(query.FundId) ? "default-fund" : query.FundId.Trim();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 500);
        var offset = (page - 1) * pageSize;

        const string countSql = """
            SELECT COUNT(*)::int
            FROM fund_balance.investor_certificate_positions
            WHERE fund_id = @fundId AND units_balance > 0
            """;

        const string rowsSql = """
            WITH ft AS (
                SELECT COALESCE(SUM(units_balance), 0) AS total_units
                FROM fund_balance.investor_certificate_positions
                WHERE fund_id = @fundId
            )
            SELECT
                p.investor_id AS "InvestorId",
                p.units_balance AS "UnitsBalance",
                p.updated_at_utc AS "UpdatedAtUtc",
                ft.total_units AS "TotalFundUnits"
            FROM fund_balance.investor_certificate_positions p
            CROSS JOIN ft
            WHERE p.fund_id = @fundId AND p.units_balance > 0
            ORDER BY p.units_balance DESC, p.investor_id
            LIMIT @limit OFFSET @offset
            """;

        await using var connection = _connectionFactory();
        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, new { fundId }, cancellationToken: cancellationToken));

        var rows = (await connection.QueryAsync<CertificateCapRow>(
            new CommandDefinition(rowsSql, new { fundId, limit = pageSize, offset }, cancellationToken: cancellationToken)))
            .ToList();

        var items = rows.Select(r => new FundCapTableEntryDto
        {
            InvestorId = r.InvestorId,
            UnitsBalance = r.UnitsBalance,
            TotalFundUnitsOutstanding = r.TotalFundUnits,
            OwnershipPercentage = CertificateOwnershipMath.ComputeOwnershipPercentage(r.UnitsBalance, r.TotalFundUnits),
            UpdatedAtUtc = r.UpdatedAtUtc
        }).ToList();

        return new FundCapTableResponseDto
        {
            FundId = fundId,
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = items
        };
    }

    private sealed class CertificateCapRow
    {
        public Guid InvestorId { get; set; }
        public decimal UnitsBalance { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public decimal TotalFundUnits { get; set; }
    }

    public async Task<IReadOnlyList<CertificateLedgerReconciliationRowDto>> GetCertificateLedgerReconciliationAsync(
        string? fundId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            WITH funds AS (
                SELECT DISTINCT fund_id FROM fund_balance.investor_certificate_positions
                UNION
                SELECT DISTINCT fund_id FROM fund_balance.certificate_movements
            ),
            agg AS (
                SELECT
                    f.fund_id,
                    (
                        SELECT COALESCE(SUM(units_balance), 0)
                        FROM fund_balance.investor_certificate_positions i
                        WHERE i.fund_id = f.fund_id
                    ) AS position_sum,
                    (
                        SELECT COALESCE(SUM(
                            CASE
                                WHEN type = 'Issuance' THEN units
                                WHEN type = 'Redemption' THEN -units
                                ELSE 0
                            END
                        ), 0)
                        FROM fund_balance.certificate_movements m
                        WHERE m.fund_id = f.fund_id
                    ) AS movement_net
                FROM funds f
            )
            SELECT
                fund_id AS "FundId",
                position_sum AS "PositionsSumUnits",
                movement_net AS "MovementsNetUnits"
            FROM agg
            WHERE (@fundId::text IS NULL OR fund_id = @fundId::text)
            ORDER BY fund_id
            """;

        var fid = string.IsNullOrWhiteSpace(fundId) ? null : fundId.Trim();
        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<ReconciliationRow>(
            new CommandDefinition(sql, new { fundId = fid }, cancellationToken: cancellationToken));

        return rows
            .Select(r => new CertificateLedgerReconciliationRowDto
            {
                FundId = r.FundId,
                PositionsSumUnits = r.PositionsSumUnits,
                MovementsNetUnits = r.MovementsNetUnits,
                IsConsistent = r.PositionsSumUnits == r.MovementsNetUnits
            })
            .ToList();
    }

    private sealed class ReconciliationRow
    {
        public string FundId { get; set; } = "";
        public decimal PositionsSumUnits { get; set; }
        public decimal MovementsNetUnits { get; set; }
    }

    private static string NormalizeFundId(string fundId)
    {
        var normalized = fundId?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("fundId is required.");
        }

        if (normalized.Length > 50)
        {
            throw new InvalidOperationException("fundId exceeds max length (50).");
        }

        return normalized;
    }

    private static string NormalizeFundName(string name)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Fund name is required.");
        }

        if (normalized.Length > 255)
        {
            throw new InvalidOperationException("Fund name exceeds max length (255).");
        }

        return normalized;
    }

    private static string NormalizeCurrency(string currency)
    {
        var normalized = currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Currency is required.");
        }

        if (normalized.Length > 10)
        {
            throw new InvalidOperationException("Currency exceeds max length (10).");
        }

        return normalized;
    }

    private static string NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return "active";
        }

        var normalized = status.Trim().ToLowerInvariant();
        return normalized switch
        {
            "active" => "active",
            "pending" => "pending",
            "closed" => "closed",
            _ => throw new InvalidOperationException("Status must be one of: active, pending, closed.")
        };
    }

    private static async Task<FundDetailsDto?> GetFundByIdInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string fundId,
        bool includeDeleted,
        CancellationToken cancellationToken)
    {
        const string sql = NavOverlayCtes + """
            select
                f.fund_id as FundId,
                f.name as Name,
                f.currency as Currency,
                coalesce(ln.nav_per_share, f.nav) as Nav,
                coalesce(
                    ln.calculation_date,
                    (f.nav_date::timestamp at time zone 'UTC'),
                    (current_date::timestamp at time zone 'UTC')
                ) as NavDate,
                coalesce(ln.total_assets, f.aum) as Aum,
                case
                    when ln.fund_id is not null and p.prior_total_assets is not null and p.prior_total_assets > 0
                        then ((ln.total_assets - p.prior_total_assets) / p.prior_total_assets) * 100.0
                    when ln.fund_id is not null then null
                    else f.aum_change_1d
                end as AumChange1d,
                f.cash_pct as CashPercentage,
                f.investor_count as InvestorCount,
                lower(f.status) as Status,
                f.is_deleted as IsDeleted,
                f.created_at_utc as CreatedAtUtc,
                f.created_by as CreatedBy,
                f.updated_at_utc as UpdatedAtUtc,
                f.updated_by as UpdatedBy,
                f.deleted_at_utc as DeletedAtUtc,
                f.deleted_by as DeletedBy
            from fund_balance.fund_admin_summaries f
            left join latest_nav ln on ln.fund_id = f.fund_id
            left join prior_nav p on p.fund_id = f.fund_id
            where f.fund_id = @fundId
              and (@includeDeleted = true or f.is_deleted = false)
            """;

        const string fallbackSql = """
            select
                fund_id as FundId,
                name as Name,
                currency as Currency,
                nav as Nav,
                (coalesce(nav_date, current_date)::timestamp at time zone 'UTC') as NavDate,
                aum as Aum,
                aum_change_1d as AumChange1d,
                cash_pct as CashPercentage,
                investor_count as InvestorCount,
                lower(status) as Status,
                is_deleted as IsDeleted,
                created_at_utc as CreatedAtUtc,
                created_by as CreatedBy,
                updated_at_utc as UpdatedAtUtc,
                updated_by as UpdatedBy,
                deleted_at_utc as DeletedAtUtc,
                deleted_by as DeletedBy
            from fund_balance.fund_admin_summaries
            where fund_id = @fundId
              and (@includeDeleted = true or is_deleted = false)
            """;

        try
        {
            return await connection.QuerySingleOrDefaultAsync<FundDetailsDto>(
                new CommandDefinition(
                    sql,
                    new { fundId, includeDeleted },
                    transaction,
                    cancellationToken: cancellationToken));
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            return await connection.QuerySingleOrDefaultAsync<FundDetailsDto>(
                new CommandDefinition(
                    fallbackSql,
                    new { fundId, includeDeleted },
                    transaction,
                    cancellationToken: cancellationToken));
        }
    }

    private static InvestorCertificatePositionDto ToPositionDto(CertificatePositionRow row)
    {
        var total = row.TotalFundUnits;
        return new InvestorCertificatePositionDto
        {
            InvestorId = row.InvestorId,
            FundId = row.FundId,
            UnitsBalance = row.UnitsBalance,
            TotalFundUnitsOutstanding = total,
            OwnershipPercentage = CertificateOwnershipMath.ComputeOwnershipPercentage(row.UnitsBalance, total),
            UpdatedAtUtc = row.UpdatedAtUtc
        };
    }

    public async Task<IReadOnlyList<InvestorCertificateMovementDto>> GetInvestorCertificateMovementsAsync(
        Guid investorId,
        string? fundId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        const string sql = """
            select
                movement_id as MovementId,
                investor_id as InvestorId,
                fund_id as FundId,
                case
                    when type = 'Issuance' then 1
                    when type = 'Redemption' then 2
                end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                occurred_at_utc as OccurredAtUtc
            from fund_balance.certificate_movements
            where investor_id = @investorId
              and (@fundId::text is null or fund_id = @fundId::text)
            order by occurred_at_utc desc, movement_id desc
            limit @limit offset @offset
            """;

        var normalizedPage = Math.Max(1, page);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (normalizedPage - 1) * normalizedPageSize;
        var normalizedFundId = string.IsNullOrWhiteSpace(fundId) ? null : fundId.Trim();

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(
                sql,
                new { investorId, fundId = normalizedFundId, limit = normalizedPageSize, offset },
                cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<InvestorCertificateMovementDto> PostInvestorCertificateMovementAsync(
        Guid investorId,
        string fundId,
        CertificateMovementType type,
        decimal units,
        decimal amount,
        string currency,
        string? referenceId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        const string selectByIdempotencySql = """
            select
                movement_id as MovementId,
                investor_id as InvestorId,
                fund_id as FundId,
                case
                    when type = 'Issuance' then 1
                    when type = 'Redemption' then 2
                end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                occurred_at_utc as OccurredAtUtc
            from fund_balance.certificate_movements
            where idempotency_key = @idempotencyKey
            """;

        const string insertMovementSql = """
            insert into fund_balance.certificate_movements (
                investor_id, fund_id, type, units, amount, currency, reference_id, idempotency_key, occurred_at_utc
            ) values (
                @investorId, @fundId, @type, @units, @amount, @currency, @referenceId, @idempotencyKey, now()
            );
            """;

        const string updatePositionSql = """
            insert into fund_balance.investor_certificate_positions (investor_id, fund_id, units_balance, updated_at_utc)
            values (@investorId, @fundId, @deltaUnits, now())
            on conflict (investor_id, fund_id)
            do update
            set units_balance = fund_balance.investor_certificate_positions.units_balance + excluded.units_balance,
                updated_at_utc = now()
            returning units_balance;
            """;

        const string getPositionSql = """
            select coalesce(units_balance, 0)
            from fund_balance.investor_certificate_positions
            where investor_id = @investorId and fund_id = @fundId
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await connection.QuerySingleOrDefaultAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, tx, cancellationToken: cancellationToken));
        if (existing is not null)
        {
            await tx.CommitAsync(cancellationToken);
            await SyncCertificateMoneyFlowAsync(
                fundId,
                $"certificate-movement:{idempotencyKey}",
                type,
                amount,
                currency,
                investorId,
                referenceId,
                investorId.ToString(),
                cancellationToken);
            return existing;
        }

        var deltaUnits = type == CertificateMovementType.Issuance ? units : -units;
        if (type == CertificateMovementType.Redemption)
        {
            var currentUnits = await connection.ExecuteScalarAsync<decimal?>(
                new CommandDefinition(getPositionSql, new { investorId, fundId }, tx, cancellationToken: cancellationToken)) ?? 0m;
            if (currentUnits < units)
            {
                throw new InvalidOperationException("Insufficient certificate units for redemption.");
            }
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertMovementSql,
                new
                {
                    investorId,
                    fundId,
                    type = type.ToString(),
                    units,
                    amount,
                    currency,
                    referenceId,
                    idempotencyKey
                },
                tx,
                cancellationToken: cancellationToken));

        await connection.ExecuteScalarAsync<decimal>(
            new CommandDefinition(
                updatePositionSql,
                new { investorId, fundId, deltaUnits },
                tx,
                cancellationToken: cancellationToken));

        var created = await connection.QuerySingleAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, tx, cancellationToken: cancellationToken));

        await tx.CommitAsync(cancellationToken);

        await SyncCertificateMoneyFlowAsync(
            fundId,
            $"certificate-movement:{idempotencyKey}",
            type,
            amount,
            currency,
            investorId,
            referenceId,
            investorId.ToString(),
            cancellationToken);

        return created;
    }

    public async Task<AdminCertificateRequestDto> CreateCertificateRequestAsync(
        AdminCertificateRequestCreateDto request,
        Guid submittedBy,
        CancellationToken cancellationToken)
    {
        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? Guid.NewGuid().ToString("N")
            : request.IdempotencyKey.Trim();

        const string selectByIdempotencySql = """
            select
                request_id as RequestId,
                investor_id as InvestorId,
                fund_id as FundId,
                case when type = 'Issuance' then 1 when type = 'Redemption' then 2 end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                case
                    when status = 'Submitted' then 1
                    when status = 'Approved' then 2
                    when status = 'Rejected' then 3
                    when status = 'Executed' then 4
                end as Status,
                submitted_by as SubmittedBy,
                reviewed_by as ReviewedBy,
                executed_movement_id as ExecutedMovementId,
                note as Note,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                created_at_utc as CreatedAtUtc,
                reviewed_at_utc as ReviewedAtUtc,
                executed_at_utc as ExecutedAtUtc
            from fund_balance.certificate_requests
            where idempotency_key = @idempotencyKey
            """;

        const string insertSql = """
            insert into fund_balance.certificate_requests (
                investor_id, fund_id, type, units, amount, currency, status, submitted_by, note, reference_id, idempotency_key
            ) values (
                @investorId, @fundId, @type, @units, @amount, @currency, @status, @submittedBy, @note, @referenceId, @idempotencyKey
            );
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await connection.QuerySingleOrDefaultAsync<AdminCertificateRequestDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, tx, cancellationToken: cancellationToken));
        if (existing is not null)
        {
            await tx.CommitAsync(cancellationToken);
            return existing;
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertSql,
                new
                {
                    investorId = request.InvestorId,
                    fundId = string.IsNullOrWhiteSpace(request.FundId) ? "default-fund" : request.FundId.Trim(),
                    type = request.Type.ToString(),
                    units = request.Units,
                    amount = request.Amount,
                    currency = string.IsNullOrWhiteSpace(request.Currency) ? "VND" : request.Currency.Trim().ToUpperInvariant(),
                    status = CertificateRequestStatus.Submitted.ToString(),
                    submittedBy,
                    note = request.Note,
                    referenceId = string.IsNullOrWhiteSpace(request.ReferenceId) ? null : request.ReferenceId.Trim(),
                    idempotencyKey
                },
                tx,
                cancellationToken: cancellationToken));

        var created = await connection.QuerySingleAsync<AdminCertificateRequestDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, tx, cancellationToken: cancellationToken));

        await tx.CommitAsync(cancellationToken);
        await _certificateNotificationPublisher.PublishStatusChangedAsync(created, submittedBy, cancellationToken);
        return created;
    }

    public Task<AdminCertificateRequestDto> CreateInvestorCertificateRequestAsync(
        InvestorCertificateRequestSubmitDto request,
        Guid investorId,
        CancellationToken cancellationToken)
    {
        var adminDto = new AdminCertificateRequestCreateDto
        {
            InvestorId = investorId,
            FundId = request.FundId,
            Type = request.Type,
            Units = request.Units,
            Amount = request.Amount,
            Currency = request.Currency,
            Note = request.Note,
            ReferenceId = request.ReferenceId,
            IdempotencyKey = request.IdempotencyKey
        };
        return CreateCertificateRequestAsync(adminDto, investorId, cancellationToken);
    }

    public async Task<IReadOnlyList<AdminCertificateRequestDto>> GetCertificateRequestsAsync(
        AdminCertificateRequestsQuery query,
        CancellationToken cancellationToken)
    {
        const string sql = """
            select
                request_id as RequestId,
                investor_id as InvestorId,
                fund_id as FundId,
                case when type = 'Issuance' then 1 when type = 'Redemption' then 2 end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                case
                    when status = 'Submitted' then 1
                    when status = 'Approved' then 2
                    when status = 'Rejected' then 3
                    when status = 'Executed' then 4
                end as Status,
                submitted_by as SubmittedBy,
                reviewed_by as ReviewedBy,
                executed_movement_id as ExecutedMovementId,
                note as Note,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                created_at_utc as CreatedAtUtc,
                reviewed_at_utc as ReviewedAtUtc,
                executed_at_utc as ExecutedAtUtc
            from fund_balance.certificate_requests
            where (@status::text is null or status = @status::text)
              and (@investorId is null or investor_id = @investorId)
              and (@fundId::text is null or fund_id = @fundId::text)
            order by created_at_utc desc, request_id desc
            limit @limit offset @offset
            """;

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<AdminCertificateRequestDto>(
            new CommandDefinition(
                sql,
                new
                {
                    status = query.Status?.ToString(),
                    investorId = query.InvestorId,
                    fundId = string.IsNullOrWhiteSpace(query.FundId) ? null : query.FundId.Trim(),
                    limit = pageSize,
                    offset
                },
                cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<AdminCertificateRequestDto?> GetCertificateRequestByIdAsync(Guid requestId, CancellationToken cancellationToken)
    {
        const string sql = """
            select
                request_id as RequestId,
                investor_id as InvestorId,
                fund_id as FundId,
                case when type = 'Issuance' then 1 when type = 'Redemption' then 2 end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                case
                    when status = 'Submitted' then 1
                    when status = 'Approved' then 2
                    when status = 'Rejected' then 3
                    when status = 'Executed' then 4
                end as Status,
                submitted_by as SubmittedBy,
                reviewed_by as ReviewedBy,
                executed_movement_id as ExecutedMovementId,
                note as Note,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                created_at_utc as CreatedAtUtc,
                reviewed_at_utc as ReviewedAtUtc,
                executed_at_utc as ExecutedAtUtc
            from fund_balance.certificate_requests
            where request_id = @requestId
            """;
        await using var connection = _connectionFactory();
        return await connection.QuerySingleOrDefaultAsync<AdminCertificateRequestDto>(
            new CommandDefinition(sql, new { requestId }, cancellationToken: cancellationToken));
    }

    public async Task<AdminCertificateRequestDto?> ApproveCertificateRequestAsync(
        Guid requestId,
        Guid reviewerId,
        string? note,
        CancellationToken cancellationToken)
    {
        const string markApprovedSql = """
            update fund_balance.certificate_requests
            set status = 'Approved',
                reviewed_by = @reviewerId,
                reviewed_at_utc = now(),
                note = coalesce(@note, note)
            where request_id = @requestId and status = 'Submitted';
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var request = await GetCertificateRequestByIdInternalAsync(connection, tx, requestId, cancellationToken);
        if (request is null)
        {
            await tx.RollbackAsync(cancellationToken);
            return null;
        }

        if (request.Status == CertificateRequestStatus.Executed || request.Status == CertificateRequestStatus.Rejected)
        {
            await tx.CommitAsync(cancellationToken);
            return request;
        }

        // Idempotent: list cache can lag behind after a successful approve (client refetch window).
        if (request.Status == CertificateRequestStatus.Approved)
        {
            await tx.CommitAsync(cancellationToken);
            return request;
        }

        if (request.Status != CertificateRequestStatus.Submitted)
        {
            throw new InvalidOperationException("Only submitted requests can be approved.");
        }

        await connection.ExecuteAsync(
            new CommandDefinition(markApprovedSql, new { requestId, reviewerId, note }, tx, cancellationToken: cancellationToken));

        var updated = await GetCertificateRequestByIdInternalAsync(connection, tx, requestId, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        if (updated is not null)
        {
            await _certificateNotificationPublisher.PublishStatusChangedAsync(updated, reviewerId, cancellationToken);
        }

        return updated;
    }

    public async Task<AdminCertificateRequestDto?> ExecuteCertificateRequestAsync(
        Guid requestId,
        Guid executorId,
        string? note,
        CancellationToken cancellationToken)
    {
        const string markExecutedSql = """
            update fund_balance.certificate_requests
            set status = 'Executed',
                executed_movement_id = @movementId,
                executed_at_utc = now(),
                note = coalesce(@note, note)
            where request_id = @requestId and status = 'Approved';
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var request = await GetCertificateRequestByIdInternalAsync(connection, tx, requestId, cancellationToken);
        if (request is null)
        {
            await tx.RollbackAsync(cancellationToken);
            return null;
        }

        if (request.Status == CertificateRequestStatus.Executed)
        {
            await tx.CommitAsync(cancellationToken);
            var executedReference = string.IsNullOrWhiteSpace(request.ReferenceId)
                ? request.Note
                : request.ReferenceId;
            await SyncCertificateMoneyFlowForRequestAsync(request, executorId, executedReference, cancellationToken);
            return request;
        }

        if (request.Status == CertificateRequestStatus.Rejected)
        {
            throw new InvalidOperationException("Rejected requests cannot be executed.");
        }

        if (request.Status != CertificateRequestStatus.Approved)
        {
            throw new InvalidOperationException("Only approved requests can be executed.");
        }

        if (_ledgerOptions.RequireWalletBalanceOnIssuanceApprove && request.Type == CertificateMovementType.Issuance)
        {
            const string walletSql = """
                select coalesce(balance, 0)
                from fund_balance.investor_wallet_balances
                where investor_id = @investorId and upper(currency) = upper(@currency)
                """;
            var walletBalance = await connection.ExecuteScalarAsync<decimal?>(
                new CommandDefinition(
                    walletSql,
                    new { investorId = request.InvestorId, currency = request.Currency },
                    tx,
                    cancellationToken: cancellationToken)) ?? 0m;
            if (walletBalance < request.Amount)
            {
                throw new InvalidOperationException(
                    "Insufficient wallet balance to execute this issuance request for the stated amount and currency.");
            }
        }

        var movementReference = string.IsNullOrWhiteSpace(request.ReferenceId)
            ? (string.IsNullOrWhiteSpace(note) ? request.Note : note)
            : request.ReferenceId.Trim();

        var movement = await PostInvestorCertificateMovementInternalAsync(
            connection,
            tx,
            request.InvestorId,
            request.FundId,
            request.Type,
            request.Units,
            request.Amount,
            request.Currency,
            movementReference,
            $"execution:{request.RequestId}",
            cancellationToken);

        await SyncCertificateMoneyFlowForRequestAsync(request, executorId, movementReference, cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(markExecutedSql, new { requestId, movementId = movement.MovementId, note }, tx, cancellationToken: cancellationToken));

        var updated = await GetCertificateRequestByIdInternalAsync(connection, tx, requestId, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        if (updated is not null)
        {
            await _certificateNotificationPublisher.PublishStatusChangedAsync(updated, executorId, cancellationToken);
        }

        return updated;
    }

    public async Task<AdminCertificateRequestDto?> RejectCertificateRequestAsync(
        Guid requestId,
        Guid reviewerId,
        string note,
        CancellationToken cancellationToken)
    {
        const string sql = """
            update fund_balance.certificate_requests
            set status = 'Rejected',
                reviewed_by = @reviewerId,
                reviewed_at_utc = now(),
                note = @note
            where request_id = @requestId and status = 'Submitted';
            """;

        await using var connection = _connectionFactory();
        var request = await GetCertificateRequestByIdAsync(requestId, cancellationToken);
        if (request is null)
        {
            return null;
        }

        if (request.Status is CertificateRequestStatus.Rejected or CertificateRequestStatus.Executed)
        {
            return request;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { requestId, reviewerId, note },
            cancellationToken: cancellationToken));

        var rejected = await GetCertificateRequestByIdAsync(requestId, cancellationToken);
        if (rejected is not null)
        {
            await _certificateNotificationPublisher.PublishStatusChangedAsync(rejected, reviewerId, cancellationToken);
        }

        return rejected;
    }

    public Task<InvestorCertificatePositionDto> GetInvestorCertificatePositionForAdminAsync(
        Guid investorId,
        string fundId,
        CancellationToken cancellationToken)
        => GetInvestorCertificatePositionAsync(investorId, fundId, cancellationToken);

    public Task<IReadOnlyList<InvestorCertificateMovementDto>> GetInvestorCertificateMovementsForAdminAsync(
        Guid investorId,
        string fundId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
        => GetInvestorCertificateMovementsAsync(investorId, fundId, page, pageSize, cancellationToken);

    private static async Task<AdminCertificateRequestDto?> GetCertificateRequestByIdInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid requestId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            select
                request_id as RequestId,
                investor_id as InvestorId,
                fund_id as FundId,
                case when type = 'Issuance' then 1 when type = 'Redemption' then 2 end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                case
                    when status = 'Submitted' then 1
                    when status = 'Approved' then 2
                    when status = 'Rejected' then 3
                    when status = 'Executed' then 4
                end as Status,
                submitted_by as SubmittedBy,
                reviewed_by as ReviewedBy,
                executed_movement_id as ExecutedMovementId,
                note as Note,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                created_at_utc as CreatedAtUtc,
                reviewed_at_utc as ReviewedAtUtc,
                executed_at_utc as ExecutedAtUtc
            from fund_balance.certificate_requests
            where request_id = @requestId
            """;
        return await connection.QuerySingleOrDefaultAsync<AdminCertificateRequestDto>(
            new CommandDefinition(sql, new { requestId }, transaction, cancellationToken: cancellationToken));
    }

    private static async Task<InvestorCertificateMovementDto> PostInvestorCertificateMovementInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid investorId,
        string fundId,
        CertificateMovementType type,
        decimal units,
        decimal amount,
        string currency,
        string? referenceId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        const string selectByIdempotencySql = """
            select
                movement_id as MovementId,
                investor_id as InvestorId,
                fund_id as FundId,
                case
                    when type = 'Issuance' then 1
                    when type = 'Redemption' then 2
                end as Type,
                units as Units,
                amount as Amount,
                currency as Currency,
                reference_id as ReferenceId,
                idempotency_key as IdempotencyKey,
                occurred_at_utc as OccurredAtUtc
            from fund_balance.certificate_movements
            where idempotency_key = @idempotencyKey
            """;

        const string insertMovementSql = """
            insert into fund_balance.certificate_movements (
                investor_id, fund_id, type, units, amount, currency, reference_id, idempotency_key, occurred_at_utc
            ) values (
                @investorId, @fundId, @type, @units, @amount, @currency, @referenceId, @idempotencyKey, now()
            );
            """;

        const string updatePositionSql = """
            insert into fund_balance.investor_certificate_positions (investor_id, fund_id, units_balance, updated_at_utc)
            values (@investorId, @fundId, @deltaUnits, now())
            on conflict (investor_id, fund_id)
            do update
            set units_balance = fund_balance.investor_certificate_positions.units_balance + excluded.units_balance,
                updated_at_utc = now()
            returning units_balance;
            """;

        const string getPositionSql = """
            select coalesce(units_balance, 0)
            from fund_balance.investor_certificate_positions
            where investor_id = @investorId and fund_id = @fundId
            """;

        var existing = await connection.QuerySingleOrDefaultAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, transaction, cancellationToken: cancellationToken));
        if (existing is not null)
        {
            return existing;
        }

        var deltaUnits = type == CertificateMovementType.Issuance ? units : -units;
        if (type == CertificateMovementType.Redemption)
        {
            var currentUnits = await connection.ExecuteScalarAsync<decimal?>(
                new CommandDefinition(getPositionSql, new { investorId, fundId }, transaction, cancellationToken: cancellationToken)) ?? 0m;
            if (currentUnits < units)
            {
                throw new InvalidOperationException("Insufficient certificate units for redemption.");
            }
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertMovementSql,
                new
                {
                    investorId,
                    fundId,
                    type = type.ToString(),
                    units,
                    amount,
                    currency,
                    referenceId,
                    idempotencyKey
                },
                transaction,
                cancellationToken: cancellationToken));

        await connection.ExecuteScalarAsync<decimal>(
            new CommandDefinition(
                updatePositionSql,
                new { investorId, fundId, deltaUnits },
                transaction,
                cancellationToken: cancellationToken));

        await ApplyWalletImpactForCertificateMovementAsync(
            connection,
            transaction,
            investorId,
            fundId,
            type,
            amount,
            currency,
            referenceId,
            idempotencyKey,
            cancellationToken);

        return await connection.QuerySingleAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, transaction, cancellationToken: cancellationToken));
    }

    private static async Task ApplyWalletImpactForCertificateMovementAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid investorId,
        string fundId,
        CertificateMovementType type,
        decimal amount,
        string currency,
        string? referenceId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Certificate movement amount must be greater than zero.");
        }

        const string walletBalanceSql = """
            select coalesce(balance, 0)
            from fund_balance.investor_wallet_balances
            where investor_id = @investorId and upper(currency) = upper(@currency)
            """;

        const string insertWalletEntrySql = """
            insert into fund_balance.investor_wallet_credits (
                transaction_id, investor_id, amount, currency, provider, method, note, reference_id, occurred_at_utc, credited_at_utc, idempotency_key
            ) values (
                @transactionId, @investorId, @amount, @currency, @provider, @method, @note, @referenceId, now(), now(), @walletIdempotencyKey
            );
            """;

        const string upsertWalletBalanceSql = """
            insert into fund_balance.investor_wallet_balances (investor_id, currency, balance, updated_at_utc)
            values (@investorId, @currency, @amount, now())
            on conflict (investor_id, currency)
            do update set
                balance = fund_balance.investor_wallet_balances.balance + excluded.balance,
                updated_at_utc = now();
            """;

        var signedAmount = type == CertificateMovementType.Issuance ? -amount : amount;
        if (signedAmount < 0)
        {
            var walletBalance = await connection.ExecuteScalarAsync<decimal?>(
                new CommandDefinition(
                    walletBalanceSql,
                    new { investorId, currency },
                    transaction,
                    cancellationToken: cancellationToken)) ?? 0m;

            if (walletBalance < amount)
            {
                throw new InvalidOperationException("Insufficient wallet balance to complete this certificate purchase.");
            }
        }

        var provider = "CertificateTrade";
        var method = type == CertificateMovementType.Issuance ? "Debit" : "Credit";
        var note = type == CertificateMovementType.Issuance
            ? $"Certificate purchase for fund {fundId}"
            : $"Certificate sale for fund {fundId}";
        var walletIdempotencyKey = $"wallet:{idempotencyKey}";

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertWalletEntrySql,
                new
                {
                    transactionId = Guid.NewGuid(),
                    investorId,
                    amount = signedAmount,
                    currency,
                    provider,
                    method,
                    note,
                    referenceId,
                    walletIdempotencyKey
                },
                transaction,
                cancellationToken: cancellationToken));

        await connection.ExecuteAsync(
            new CommandDefinition(
                upsertWalletBalanceSql,
                new
                {
                    investorId,
                    currency,
                    amount = signedAmount
                },
                transaction,
                cancellationToken: cancellationToken));
    }

    // Investor Voting Methods Implementation
    public async Task<VotingProposalDto> CreateVotingProposalAsync(
        VotingProposalCreateDto request,
        Guid createdBy,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // First, create the proposal
            const string insertProposalSql = """
                INSERT INTO fund_balance.investor_voting_proposals (
                    fund_id, title, description, proposal_type, voting_method, 
                    voting_threshold_percent, quorum_percent, created_by, 
                    voting_start_utc, voting_end_utc, status
                ) VALUES (
                    @FundId, @Title, @Description, @ProposalType, @VotingMethod,
                    @VotingThresholdPercent, @QuorumPercent, @CreatedBy,
                    @VotingStartUtc, @VotingEndUtc, 'DRAFT'
                )
                RETURNING 
                    proposal_id as ProposalId,
                    fund_id as FundId,
                    title as Title,
                    description as Description,
                    proposal_type as ProposalType,
                    voting_method as VotingMethod,
                    voting_threshold_percent as VotingThresholdPercent,
                    quorum_percent as QuorumPercent,
                    created_by as CreatedBy,
                    created_at_utc as CreatedAtUtc,
                    voting_start_utc as VotingStartUtc,
                    voting_end_utc as VotingEndUtc,
                    status as Status,
                    total_eligible_votes as TotalEligibleVotes,
                    total_votes_cast as TotalVotesCast,
                    votes_for as VotesFor,
                    votes_against as VotesAgainst,
                    votes_abstain as VotesAbstain,
                    result_calculated_at_utc as ResultCalculatedAtUtc,
                    decision_notes as DecisionNotes
                """;

            var proposal = await connection.QuerySingleAsync<VotingProposalDto>(
                new CommandDefinition(
                    insertProposalSql,
                    new
                    {
                        request.FundId,
                        request.Title,
                        request.Description,
                        request.ProposalType,
                        request.VotingMethod,
                        request.VotingThresholdPercent,
                        request.QuorumPercent,
                        CreatedBy = createdBy,
                        request.VotingStartUtc,
                        request.VotingEndUtc
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            // Create default voting options (For, Against, Abstain)
            const string insertOptionSql = """
                INSERT INTO fund_balance.investor_voting_options (
                    proposal_id, option_value, display_label, description, sort_order
                ) VALUES 
                    (@ProposalId, 'FOR', 'For', 'Vote in favor of the proposal', 1),
                    (@ProposalId, 'AGAINST', 'Against', 'Vote against the proposal', 2),
                    (@ProposalId, 'ABSTAIN', 'Abstain', 'Abstain from voting', 3)
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertOptionSql,
                    new { ProposalId = proposal.ProposalId },
                    transaction,
                    cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return proposal;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<VotingProposalDto>> GetVotingProposalsAsync(
        VotingProposalsQuery query,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();

        var sql = """
            SELECT 
                proposal_id as ProposalId,
                fund_id as FundId,
                title as Title,
                description as Description,
                proposal_type as ProposalType,
                voting_method as VotingMethod,
                voting_threshold_percent as VotingThresholdPercent,
                quorum_percent as QuorumPercent,
                created_by as CreatedBy,
                created_at_utc as CreatedAtUtc,
                voting_start_utc as VotingStartUtc,
                voting_end_utc as VotingEndUtc,
                status as Status,
                total_eligible_votes as TotalEligibleVotes,
                total_votes_cast as TotalVotesCast,
                votes_for as VotesFor,
                votes_against as VotesAgainst,
                votes_abstain as VotesAbstain,
                result_calculated_at_utc as ResultCalculatedAtUtc,
                decision_notes as DecisionNotes
            FROM fund_balance.investor_voting_proposals
            WHERE 1=1
            """;

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.FundId))
        {
            sql += " AND fund_id = @FundId";
            parameters.Add("FundId", query.FundId);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            sql += " AND status = @Status";
            parameters.Add("Status", query.Status);
        }

        if (query.FromDate.HasValue)
        {
            sql += " AND created_at_utc >= @FromDate";
            parameters.Add("FromDate", query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            sql += " AND created_at_utc <= @ToDate";
            parameters.Add("ToDate", query.ToDate.Value);
        }

        sql += " ORDER BY created_at_utc DESC";
        sql += " LIMIT @PageSize OFFSET @Offset";

        parameters.Add("PageSize", query.PageSize);
        parameters.Add("Offset", (query.Page - 1) * query.PageSize);

        var proposals = await connection.QueryAsync<VotingProposalDto>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return proposals.ToList();
    }

    public async Task<VotingProposalDto?> GetVotingProposalByIdAsync(
        Guid proposalId,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();

        const string sql = """
            SELECT 
                proposal_id as ProposalId,
                fund_id as FundId,
                title as Title,
                description as Description,
                proposal_type as ProposalType,
                voting_method as VotingMethod,
                voting_threshold_percent as VotingThresholdPercent,
                quorum_percent as QuorumPercent,
                created_by as CreatedBy,
                created_at_utc as CreatedAtUtc,
                voting_start_utc as VotingStartUtc,
                voting_end_utc as VotingEndUtc,
                status as Status,
                total_eligible_votes as TotalEligibleVotes,
                total_votes_cast as TotalVotesCast,
                votes_for as VotesFor,
                votes_against as VotesAgainst,
                votes_abstain as VotesAbstain,
                result_calculated_at_utc as ResultCalculatedAtUtc,
                decision_notes as DecisionNotes
            FROM fund_balance.investor_voting_proposals
            WHERE proposal_id = @ProposalId
            """;

        return await connection.QuerySingleOrDefaultAsync<VotingProposalDto>(
            new CommandDefinition(sql, new { ProposalId = proposalId }, cancellationToken: cancellationToken));
    }

    public async Task<VotingProposalDto?> PublishVotingProposalAsync(
        Guid proposalId,
        Guid publisherId,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // Check if proposal exists and is in DRAFT status
            const string checkSql = """
                SELECT status FROM fund_balance.investor_voting_proposals 
                WHERE proposal_id = @ProposalId
                """;

            var currentStatus = await connection.ExecuteScalarAsync<string>(
                new CommandDefinition(checkSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            if (currentStatus == null)
                return null;

            if (currentStatus != "DRAFT")
                throw new InvalidOperationException($"Cannot publish proposal in {currentStatus} status.");

            // Update proposal status to PUBLISHED
            const string updateSql = """
                UPDATE fund_balance.investor_voting_proposals
                SET status = 'PUBLISHED'
                WHERE proposal_id = @ProposalId
                RETURNING 
                    proposal_id as ProposalId,
                    fund_id as FundId,
                    title as Title,
                    description as Description,
                    proposal_type as ProposalType,
                    voting_method as VotingMethod,
                    voting_threshold_percent as VotingThresholdPercent,
                    quorum_percent as QuorumPercent,
                    created_by as CreatedBy,
                    created_at_utc as CreatedAtUtc,
                    voting_start_utc as VotingStartUtc,
                    voting_end_utc as VotingEndUtc,
                    status as Status,
                    total_eligible_votes as TotalEligibleVotes,
                    total_votes_cast as TotalVotesCast,
                    votes_for as VotesFor,
                    votes_against as VotesAgainst,
                    votes_abstain as VotesAbstain,
                    result_calculated_at_utc as ResultCalculatedAtUtc,
                    decision_notes as DecisionNotes
                """;

            var updated = await connection.QuerySingleOrDefaultAsync<VotingProposalDto>(
                new CommandDefinition(updateSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return updated;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<InvestorVoteDto> CastVoteAsync(
        Guid proposalId,
        Guid investorId,
        CastVoteDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Check if proposal exists and is open for voting
            const string checkProposalSql = """
                SELECT status, voting_start_utc, voting_end_utc, fund_id, voting_method
                FROM fund_balance.investor_voting_proposals
                WHERE proposal_id = @ProposalId
                """;

            var proposal = await connection.QuerySingleOrDefaultAsync<dynamic>(
                new CommandDefinition(checkProposalSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            if (proposal == null)
                throw new InvalidOperationException("Proposal not found.");

            var status = (string)proposal.status;
            if (status != "PUBLISHED" && status != "VOTING_OPEN")
                throw new InvalidOperationException($"Voting is closed for this proposal. Current status: {status}");

            var nowUtc = DateTime.UtcNow;
            var votingStartUtc = (DateTime)proposal.voting_start_utc;
            var votingEndUtc = (DateTime)proposal.voting_end_utc;

            if (nowUtc < votingStartUtc)
                throw new InvalidOperationException("Voting has not started yet.");

            if (nowUtc > votingEndUtc)
                throw new InvalidOperationException("Voting period has ended.");

            // 2. Check if investor already voted
            const string checkExistingVoteSql = """
                SELECT vote_id FROM fund_balance.investor_votes
                WHERE proposal_id = @ProposalId AND investor_id = @InvestorId
                """;

            var existingVote = await connection.QuerySingleOrDefaultAsync<Guid?>(
                new CommandDefinition(checkExistingVoteSql, new { ProposalId = proposalId, InvestorId = investorId }, transaction, cancellationToken: cancellationToken));

            if (existingVote.HasValue)
                throw new InvalidOperationException("You have already voted on this proposal.");

            // 3. Check/calculate eligibility and vote weight
            const string checkEligibilitySql = """
                SELECT eligibility_id, is_eligible, vote_weight, certificate_units
                FROM fund_balance.investor_voting_eligibility
                WHERE proposal_id = @ProposalId AND investor_id = @InvestorId
                """;

            var eligibility = await connection.QuerySingleOrDefaultAsync<dynamic>(
                new CommandDefinition(checkEligibilitySql, new { ProposalId = proposalId, InvestorId = investorId }, transaction, cancellationToken: cancellationToken));

            decimal voteWeight;
            string votingMethod = (string)proposal.voting_method;

            if (votingMethod == "CERTIFICATE_WEIGHTED")
            {
                // Check eligibility record first
                if (eligibility != null)
                {
                    if (!(bool)eligibility.is_eligible)
                        throw new InvalidOperationException("You are not eligible to vote on this proposal.");

                    voteWeight = (decimal)eligibility.vote_weight;
                }
                else
                {
                    // Calculate weight from certificate position
                    const string calcWeightSql = """
                        WITH fund_info AS (
                            SELECT fund_id FROM fund_balance.investor_voting_proposals
                            WHERE proposal_id = @ProposalId
                        ),
                        investor_units AS (
                            SELECT COALESCE(units_balance, 0) AS units
                            FROM fund_balance.investor_certificate_positions p
                            CROSS JOIN fund_info f
                            WHERE p.investor_id = @InvestorId AND p.fund_id = f.fund_id
                        ),
                        total_units AS (
                            SELECT COALESCE(SUM(units_balance), 0) AS total
                            FROM fund_balance.investor_certificate_positions p
                            CROSS JOIN fund_info f
                            WHERE p.fund_id = f.fund_id
                        )
                        SELECT i.units AS investor_units, t.total AS total_units
                        FROM investor_units i, total_units t
                        """;

                    var weightRow = await connection.QuerySingleAsync<dynamic>(
                        new CommandDefinition(calcWeightSql, new { ProposalId = proposalId, InvestorId = investorId }, transaction, cancellationToken: cancellationToken));

                    decimal investorUnits = (decimal)weightRow.investor_units;
                    decimal totalUnits = (decimal)weightRow.total_units;

                    if (investorUnits <= 0)
                        throw new InvalidOperationException("You are not eligible to vote. No certificate units found.");

                    voteWeight = totalUnits > 0 ? investorUnits : 0;

                    // Record eligibility snapshot
                    const string insertEligibilitySql = """
                        INSERT INTO fund_balance.investor_voting_eligibility
                            (proposal_id, investor_id, is_eligible, certificate_units, vote_weight, snapshot_taken_utc)
                        VALUES
                            (@ProposalId, @InvestorId, true, @Units, @Weight, @Now)
                        """;

                    await connection.ExecuteAsync(
                        new CommandDefinition(insertEligibilitySql,
                            new { ProposalId = proposalId, InvestorId = investorId, Units = investorUnits, Weight = voteWeight, Now = nowUtc },
                            transaction, cancellationToken: cancellationToken));
                }
            }
            else // ONE_INVESTOR_ONE_VOTE or HYBRID_QUORUM
            {
                voteWeight = 1.0m;
            }

            // 4. Find the voting option
            const string findOptionSql = """
                SELECT option_id FROM fund_balance.investor_voting_options
                WHERE proposal_id = @ProposalId AND option_value = @OptionValue
                """;

            var optionId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                new CommandDefinition(findOptionSql,
                    new { ProposalId = proposalId, OptionValue = request.OptionValue.ToUpperInvariant() },
                    transaction, cancellationToken: cancellationToken));

            if (optionId == null)
                throw new InvalidOperationException($"Invalid vote option '{request.OptionValue}'.");

            // 5. Insert the vote
            var voteId = Guid.NewGuid();
            var idempotencyKey = $"vote:{proposalId}:{investorId}:{Guid.NewGuid():N}";

            const string insertVoteSql = """
                INSERT INTO fund_balance.investor_votes
                    (vote_id, proposal_id, investor_id, option_id, vote_value, vote_weight,
                     vote_reason, submitted_at_utc, ip_address, user_agent, idempotency_key)
                VALUES
                    (@VoteId, @ProposalId, @InvestorId, @OptionId, @VoteValue, @VoteWeight,
                     @VoteReason, @SubmittedAt, @IpAddress, @UserAgent, @IdempotencyKey)
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(insertVoteSql,
                    new
                    {
                        VoteId = voteId,
                        ProposalId = proposalId,
                        InvestorId = investorId,
                        OptionId = optionId.Value,
                        VoteValue = request.OptionValue.ToUpperInvariant(),
                        VoteWeight = voteWeight,
                        VoteReason = request.VoteReason,
                        SubmittedAt = nowUtc,
                        IpAddress = ipAddress,
                        UserAgent = userAgent,
                        IdempotencyKey = idempotencyKey
                    },
                    transaction, cancellationToken: cancellationToken));

            // 6. Update proposal vote counts if status is VOTING_OPEN (auto-update)
            // For PUBLISHED, we don't update counts until close
            if (status == "VOTING_OPEN")
            {
                const string updateCountsSql = """
                    UPDATE fund_balance.investor_voting_proposals
                    SET
                        total_votes_cast = COALESCE(total_votes_cast, 0) + @VoteWeight,
                        votes_for = CASE WHEN @VoteValue = 'FOR' THEN COALESCE(votes_for, 0) + @VoteWeight ELSE votes_for END,
                        votes_against = CASE WHEN @VoteValue = 'AGAINST' THEN COALESCE(votes_against, 0) + @VoteWeight ELSE votes_against END,
                        votes_abstain = CASE WHEN @VoteValue = 'ABSTAIN' THEN COALESCE(votes_abstain, 0) + @VoteWeight ELSE votes_abstain END
                    WHERE proposal_id = @ProposalId
                    """;

                await connection.ExecuteAsync(
                    new CommandDefinition(updateCountsSql,
                        new { ProposalId = proposalId, VoteWeight = voteWeight, VoteValue = request.OptionValue.ToUpperInvariant() },
                        transaction, cancellationToken: cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);

            return new InvestorVoteDto
            {
                VoteId = voteId,
                ProposalId = proposalId,
                VoteValue = request.OptionValue.ToUpperInvariant(),
                VoteWeight = voteWeight,
                VoteReason = request.VoteReason,
                SubmittedAtUtc = nowUtc
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<InvestorVoteDto?> GetInvestorVoteAsync(
        Guid proposalId,
        Guid investorId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                v.vote_id AS VoteId,
                v.proposal_id AS ProposalId,
                v.vote_value AS VoteValue,
                v.vote_weight AS VoteWeight,
                v.vote_reason AS VoteReason,
                v.submitted_at_utc AS SubmittedAtUtc
            FROM fund_balance.investor_votes v
            WHERE v.proposal_id = @ProposalId AND v.investor_id = @InvestorId
            """;

        await using var connection = _connectionFactory();
        return await connection.QuerySingleOrDefaultAsync<InvestorVoteDto>(
            new CommandDefinition(sql, new { ProposalId = proposalId, InvestorId = investorId }, cancellationToken: cancellationToken));
    }

    public async Task<VotingProposalDto?> CloseVotingProposalAsync(
        Guid proposalId, Guid closerId, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // Check proposal exists and can be closed
            const string getProposalSql = """
                SELECT
                    proposal_id as ProposalId,
                    fund_id as FundId,
                    title as Title,
                    description as Description,
                    proposal_type as ProposalType,
                    voting_method as VotingMethod,
                    voting_threshold_percent as VotingThresholdPercent,
                    quorum_percent as QuorumPercent,
                    created_by as CreatedBy,
                    created_at_utc as CreatedAtUtc,
                    voting_start_utc as VotingStartUtc,
                    voting_end_utc as VotingEndUtc,
                    status as Status,
                    total_eligible_votes as TotalEligibleVotes,
                    total_votes_cast as TotalVotesCast,
                    votes_for as VotesFor,
                    votes_against as VotesAgainst,
                    votes_abstain as VotesAbstain,
                    result_calculated_at_utc as ResultCalculatedAtUtc,
                    decision_notes as DecisionNotes
                FROM fund_balance.investor_voting_proposals
                WHERE proposal_id = @ProposalId
                """;

            var proposal = await connection.QuerySingleOrDefaultAsync<VotingProposalDto>(
                new CommandDefinition(getProposalSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            if (proposal == null)
                return null;

            if (proposal.Status == "VOTING_CLOSED" || proposal.Status == "PASSED" || proposal.Status == "FAILED" || proposal.Status == "CANCELLED")
                return proposal; // Already closed

            if (proposal.Status != "PUBLISHED" && proposal.Status != "VOTING_OPEN")
                throw new InvalidOperationException($"Cannot close proposal in '{proposal.Status}' status.");

            // Calculate results from votes table
            const string calculateResultsSql = """
                SELECT
                    COALESCE(SUM(vote_weight), 0) AS total_cast,
                    COALESCE(SUM(CASE WHEN vote_value = 'FOR' THEN vote_weight ELSE 0 END), 0) AS votes_for,
                    COALESCE(SUM(CASE WHEN vote_value = 'AGAINST' THEN vote_weight ELSE 0 END), 0) AS votes_against,
                    COALESCE(SUM(CASE WHEN vote_value = 'ABSTAIN' THEN vote_weight ELSE 0 END), 0) AS votes_abstain
                FROM fund_balance.investor_votes
                WHERE proposal_id = @ProposalId
                """;

            var results = await connection.QuerySingleAsync<dynamic>(
                new CommandDefinition(calculateResultsSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            decimal totalCast = (decimal)results.total_cast;
            decimal votesFor = (decimal)results.votes_for;
            decimal votesAgainst = (decimal)results.votes_against;
            decimal votesAbstain = (decimal)results.votes_abstain;

            // Calculate total eligible votes if not already recorded
            decimal totalEligibleVotes = proposal.TotalEligibleVotes ?? 0;
            if (totalEligibleVotes == 0)
            {
                const string calcEligibleSql = """
                    SELECT COALESCE(SUM(vote_weight), 0) AS total
                    FROM fund_balance.investor_voting_eligibility
                    WHERE proposal_id = @ProposalId AND is_eligible = true
                    """;

                var eligibleTotal = await connection.ExecuteScalarAsync<decimal>(
                    new CommandDefinition(calcEligibleSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

                if (eligibleTotal > 0)
                    totalEligibleVotes = eligibleTotal;
                else
                {
                    // Fallback: use total certificate units for the fund
                    const string fallbackEligibleSql = """
                        SELECT COALESCE(SUM(units_balance), 0)
                        FROM fund_balance.investor_certificate_positions p
                        WHERE p.fund_id = (SELECT fund_id FROM fund_balance.investor_voting_proposals WHERE proposal_id = @ProposalId)
                        """;

                    totalEligibleVotes = await connection.ExecuteScalarAsync<decimal>(
                        new CommandDefinition(fallbackEligibleSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));
                }
            }

            // Determine if quorum is met
            decimal quorumPercent = proposal.QuorumPercent;
            bool meetsQuorum = totalEligibleVotes > 0
                ? (totalCast / totalEligibleVotes * 100m) >= quorumPercent
                : totalCast > 0;

            // Determine if threshold is met (for percentage-based)
            decimal thresholdPercent = proposal.VotingThresholdPercent;
            bool meetsThreshold = totalCast > 0
                ? (votesFor / totalCast * 100m) >= thresholdPercent
                : false;

            // Determine result
            string newStatus;
            string decisionNotes;

            if (!meetsQuorum)
            {
                newStatus = "FAILED";
                decisionNotes = $"Proposal failed: Quorum not met. Cast votes {totalCast:F2} of {totalEligibleVotes:F2} eligible ({totalCast / (totalEligibleVotes > 0 ? totalEligibleVotes : 1) * 100:F2}%), required {quorumPercent}%.";
            }
            else if (!meetsThreshold)
            {
                newStatus = "FAILED";
                decisionNotes = $"Proposal failed: Threshold not met. For {votesFor:F2} of {totalCast:F2} cast ({votesFor / (totalCast > 0 ? totalCast : 1) * 100:F2}%), required {thresholdPercent}%.";
            }
            else
            {
                newStatus = "PASSED";
                decisionNotes = $"Proposal passed. For: {votesFor:F2}, Against: {votesAgainst:F2}, Abstain: {votesAbstain:F2}. Threshold: {thresholdPercent}%, Quorum: {quorumPercent}%.";
            }

            var nowUtc = DateTime.UtcNow;

            // First add updated_at_utc column if not exists
            const string alterTableSql = """
                ALTER TABLE fund_balance.investor_voting_proposals
                ADD COLUMN IF NOT EXISTS updated_at_utc TIMESTAMPTZ NULL;
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(alterTableSql, cancellationToken: cancellationToken));

            const string updateSql = """
                UPDATE fund_balance.investor_voting_proposals
                SET
                    status = @NewStatus,
                    total_eligible_votes = @TotalEligible,
                    total_votes_cast = @TotalCast,
                    votes_for = @VotesFor,
                    votes_against = @VotesAgainst,
                    votes_abstain = @VotesAbstain,
                    result_calculated_at_utc = @CalculatedAt,
                    decision_notes = @DecisionNotes,
                    updated_at_utc = @Now
                WHERE proposal_id = @ProposalId
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(updateSql,
                    new
                    {
                        ProposalId = proposalId,
                        NewStatus = newStatus,
                        TotalEligible = totalEligibleVotes,
                        TotalCast = totalCast,
                        VotesFor = votesFor,
                        VotesAgainst = votesAgainst,
                        VotesAbstain = votesAbstain,
                        CalculatedAt = nowUtc,
                        DecisionNotes = decisionNotes,
                        Now = nowUtc
                    },
                    transaction, cancellationToken: cancellationToken));

            // Reload the updated proposal
            var updated = await connection.QuerySingleOrDefaultAsync<VotingProposalDto>(
                new CommandDefinition(getProposalSql, new { ProposalId = proposalId }, transaction, cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return updated;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<VotingProposalResultDto?> GetVotingProposalResultsAsync(
        Guid proposalId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                proposal_id as ProposalId,
                total_eligible_votes as TotalEligibleVotes,
                total_votes_cast as TotalVotesCast,
                votes_for as VotesFor,
                votes_against as VotesAgainst,
                votes_abstain as VotesAbstain,
                voting_threshold_percent as VotingThresholdPercent,
                quorum_percent as QuorumPercent,
                status,
                result_calculated_at_utc as ResultCalculatedAtUtc,
                decision_notes as DecisionNotes
            FROM fund_balance.investor_voting_proposals
            WHERE proposal_id = @ProposalId
            """;

        await using var connection = _connectionFactory();
        var row = await connection.QuerySingleOrDefaultAsync<dynamic>(
            new CommandDefinition(sql, new { ProposalId = proposalId }, cancellationToken: cancellationToken));

        if (row == null)
            return null;

        decimal totalEligible = row.TotalEligibleVotes ?? 0m;
        decimal totalCast = row.TotalVotesCast ?? 0m;
        decimal votesFor = row.VotesFor ?? 0m;
        decimal votesAgainst = row.VotesAgainst ?? 0m;
        decimal votesAbstain = row.VotesAbstain ?? 0m;
        decimal quorumPercent = row.QuorumPercent ?? 50m;
        decimal thresholdPercent = row.VotingThresholdPercent ?? 50m;
        string status = (string)row.status;

        decimal participationRate = totalEligible > 0 ? Math.Round(totalCast / totalEligible * 100m, 2) : 0;
        decimal forPct = totalCast > 0 ? Math.Round(votesFor / totalCast * 100m, 2) : 0;
        decimal againstPct = totalCast > 0 ? Math.Round(votesAgainst / totalCast * 100m, 2) : 0;
        decimal abstainPct = totalCast > 0 ? Math.Round(votesAbstain / totalCast * 100m, 2) : 0;

        bool meetsQuorum = participationRate >= quorumPercent;
        bool meetsThreshold = forPct >= thresholdPercent;

        string result = status switch
        {
            "PASSED" => "PASSED",
            "FAILED" => "FAILED",
            "CANCELLED" => "CANCELLED",
            "VOTING_CLOSED" => meetsThreshold && meetsQuorum ? "PASSED" : "FAILED",
            _ => "PENDING"
        };

        return new VotingProposalResultDto
        {
            ProposalId = row.ProposalId,
            TotalEligibleVotes = totalEligible,
            TotalVotesCast = totalCast,
            VotesFor = votesFor,
            VotesAgainst = votesAgainst,
            VotesAbstain = votesAbstain,
            ParticipationRate = participationRate,
            ForPercentage = forPct,
            AgainstPercentage = againstPct,
            AbstainPercentage = abstainPct,
            MeetsQuorum = meetsQuorum,
            MeetsThreshold = meetsThreshold,
            Result = result,
            CalculatedAtUtc = row.ResultCalculatedAtUtc ?? DateTime.UtcNow
        };
    }

    public async Task<IReadOnlyList<VoteDto>> GetVotingProposalVotesAsync(
        Guid proposalId, VotesQuery query, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                v.vote_id as VoteId,
                v.proposal_id as ProposalId,
                v.investor_id as InvestorId,
                v.option_id as OptionId,
                v.vote_value as VoteValue,
                v.vote_weight as VoteWeight,
                v.vote_reason as VoteReason,
                v.submitted_at_utc as SubmittedAtUtc
            FROM fund_balance.investor_votes v
            WHERE v.proposal_id = @ProposalId
              AND (@InvestorId IS NULL OR v.investor_id = @InvestorId)
              AND (@VoteValue IS NULL OR v.vote_value = @VoteValue)
            ORDER BY v.submitted_at_utc DESC, v.vote_id
            LIMIT @Limit OFFSET @Offset
            """;

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<VoteDto>(
            new CommandDefinition(sql,
                new
                {
                    ProposalId = proposalId,
                    InvestorId = query.InvestorId,
                    VoteValue = query.VoteValue?.ToUpperInvariant(),
                    Limit = pageSize,
                    Offset = offset
                },
                cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<InvestorMeetingDto> CreateInvestorMeetingAsync(
        InvestorMeetingCreateDto request, Guid organizerId, CancellationToken cancellationToken)
    {
        const string insertSql = """
            INSERT INTO fund_balance.investor_voting_meetings
                (meeting_id, fund_id, title, description, meeting_type, meeting_date_utc,
                 duration_minutes, location_details, virtual_meeting_link, organizer_id,
                 created_at_utc, status)
            VALUES
                (@MeetingId, @FundId, @Title, @Description, @MeetingType, @MeetingDateUtc,
                 @DurationMinutes, @LocationDetails, @VirtualMeetingLink, @OrganizerId,
                 @CreatedAt, @Status)
            RETURNING
                meeting_id as MeetingId,
                fund_id as FundId,
                title as Title,
                description as Description,
                meeting_type as MeetingType,
                meeting_date_utc as MeetingDateUtc,
                duration_minutes as DurationMinutes,
                location_details as LocationDetails,
                virtual_meeting_link as VirtualMeetingLink,
                organizer_id as OrganizerId,
                created_at_utc as CreatedAtUtc,
                status as Status,
                total_invited as TotalInvited,
                total_attended as TotalAttended
            """;

        await using var connection = _connectionFactory();
        var meetingId = Guid.NewGuid();
        var nowUtc = DateTime.UtcNow;

        return await connection.QuerySingleAsync<InvestorMeetingDto>(
            new CommandDefinition(insertSql,
                new
                {
                    MeetingId = meetingId,
                    FundId = request.FundId,
                    Title = request.Title,
                    Description = request.Description,
                    MeetingType = request.MeetingType,
                    MeetingDateUtc = request.MeetingDateUtc,
                    DurationMinutes = request.DurationMinutes,
                    LocationDetails = request.LocationDetails,
                    VirtualMeetingLink = request.VirtualMeetingLink,
                    OrganizerId = organizerId,
                    CreatedAt = nowUtc,
                    Status = "SCHEDULED"
                },
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<InvestorMeetingDto>> GetInvestorMeetingsAsync(
        InvestorMeetingsQuery query, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                meeting_id as MeetingId,
                fund_id as FundId,
                title as Title,
                description as Description,
                meeting_type as MeetingType,
                meeting_date_utc as MeetingDateUtc,
                duration_minutes as DurationMinutes,
                location_details as LocationDetails,
                virtual_meeting_link as VirtualMeetingLink,
                organizer_id as OrganizerId,
                created_at_utc as CreatedAtUtc,
                status as Status,
                total_invited as TotalInvited,
                total_attended as TotalAttended
            FROM fund_balance.investor_voting_meetings
            WHERE 1=1
            """;

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.FundId))
        {
            sql += " AND fund_id = @FundId";
            parameters.Add("FundId", query.FundId);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            sql += " AND status = @Status";
            parameters.Add("Status", query.Status);
        }

        if (query.FromDate.HasValue)
        {
            sql += " AND meeting_date_utc >= @FromDate";
            parameters.Add("FromDate", query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            sql += " AND meeting_date_utc <= @ToDate";
            parameters.Add("ToDate", query.ToDate.Value);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        sql += " ORDER BY meeting_date_utc DESC";
        sql += " LIMIT @PageSize OFFSET @Offset";
        parameters.Add("PageSize", pageSize);
        parameters.Add("Offset", offset);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<InvestorMeetingDto>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<MeetingAttendanceDto?> UpdateMeetingAttendanceAsync(
        Guid meetingId, MeetingAttendanceUpdateDto request, Guid updatedBy, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // Check if meeting exists
            const string checkMeetingSql = """
                SELECT meeting_id FROM fund_balance.investor_voting_meetings
                WHERE meeting_id = @MeetingId
                """;

            var meetingExists = await connection.QuerySingleOrDefaultAsync<Guid?>(
                new CommandDefinition(checkMeetingSql, new { MeetingId = meetingId }, transaction, cancellationToken: cancellationToken));

            if (meetingExists == null)
                return null;

            var nowUtc = DateTime.UtcNow;
            var attendanceStatus = request.AttendanceStatus.ToUpperInvariant();
            DateTime? confirmedAtUtc = attendanceStatus == "CONFIRMED" ? nowUtc : null;
            DateTime? attendedAtUtc = attendanceStatus == "ATTENDED" ? nowUtc : null;

            const string upsertSql = """
                INSERT INTO fund_balance.investor_meeting_attendance
                    (attendance_id, meeting_id, investor_id, attendance_status,
                     confirmed_at_utc, attended_at_utc, check_in_method, proxy_investor_id, notes)
                VALUES
                    (@AttendanceId, @MeetingId, @InvestorId, @AttendanceStatus,
                     @ConfirmedAt, @AttendedAt, @CheckInMethod, @ProxyInvestorId, @Notes)
                ON CONFLICT (meeting_id, investor_id)
                DO UPDATE SET
                    attendance_status = EXCLUDED.attendance_status,
                    confirmed_at_utc = COALESCE(EXCLUDED.confirmed_at_utc, fund_balance.investor_meeting_attendance.confirmed_at_utc),
                    attended_at_utc = COALESCE(EXCLUDED.attended_at_utc, fund_balance.investor_meeting_attendance.attended_at_utc),
                    check_in_method = COALESCE(EXCLUDED.check_in_method, fund_balance.investor_meeting_attendance.check_in_method),
                    proxy_investor_id = EXCLUDED.proxy_investor_id,
                    notes = COALESCE(EXCLUDED.notes, fund_balance.investor_meeting_attendance.notes)
                RETURNING
                    attendance_id as AttendanceId,
                    meeting_id as MeetingId,
                    investor_id as InvestorId,
                    attendance_status as AttendanceStatus,
                    confirmed_at_utc as ConfirmedAtUtc,
                    attended_at_utc as AttendedAtUtc,
                    check_in_method as CheckInMethod,
                    proxy_investor_id as ProxyInvestorId,
                    notes as Notes
                """;

            var attendanceId = Guid.NewGuid();

            var result = await connection.QuerySingleAsync<MeetingAttendanceDto>(
                new CommandDefinition(upsertSql,
                    new
                    {
                        AttendanceId = attendanceId,
                        MeetingId = meetingId,
                        InvestorId = request.InvestorId,
                        AttendanceStatus = attendanceStatus,
                        ConfirmedAt = confirmedAtUtc,
                        AttendedAt = attendedAtUtc,
                        CheckInMethod = request.CheckInMethod?.ToUpperInvariant(),
                        ProxyInvestorId = request.ProxyInvestorId,
                        Notes = request.Notes
                    },
                    transaction, cancellationToken: cancellationToken));

            // Update meeting aggregated counts
            const string updateMeetingCountsSql = """
                UPDATE fund_balance.investor_voting_meetings
                SET
                    total_invited = (SELECT COUNT(*) FROM fund_balance.investor_meeting_attendance WHERE meeting_id = @MeetingId),
                    total_attended = (SELECT COUNT(*) FROM fund_balance.investor_meeting_attendance WHERE meeting_id = @MeetingId AND attendance_status = 'ATTENDED')
                WHERE meeting_id = @MeetingId
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(updateMeetingCountsSql, new { MeetingId = meetingId }, transaction, cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<InvestorVotingProposalDto>> GetInvestorVotingProposalsAsync(
        Guid investorId, InvestorVotingProposalsQuery query, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                p.proposal_id as ProposalId,
                p.fund_id as FundId,
                p.title as Title,
                p.description as Description,
                p.proposal_type as ProposalType,
                p.voting_method as VotingMethod,
                p.voting_threshold_percent as VotingThresholdPercent,
                p.quorum_percent as QuorumPercent,
                p.voting_start_utc as VotingStartUtc,
                p.voting_end_utc as VotingEndUtc,
                p.status as Status,
                v.vote_value as MyVote,
                v.vote_weight as MyVoteWeight,
                CASE WHEN v.vote_id IS NOT NULL THEN true ELSE false END as HasVoted
            FROM fund_balance.investor_voting_proposals p
            LEFT JOIN fund_balance.investor_votes v
                ON v.proposal_id = p.proposal_id AND v.investor_id = @InvestorId
            WHERE 1=1
            """;

        var parameters = new DynamicParameters();
        parameters.Add("InvestorId", investorId);

        if (!string.IsNullOrWhiteSpace(query.FundId))
        {
            sql += " AND p.fund_id = @FundId";
            parameters.Add("FundId", query.FundId);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            sql += " AND p.status = @Status";
            parameters.Add("Status", query.Status);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var offset = (page - 1) * pageSize;

        sql += " ORDER BY p.created_at_utc DESC";
        sql += " LIMIT @PageSize OFFSET @Offset";
        parameters.Add("PageSize", pageSize);
        parameters.Add("Offset", offset);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<InvestorVotingProposalQueryRow>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return rows.Select(r => new InvestorVotingProposalDto
        {
            ProposalId = r.ProposalId,
            FundId = r.FundId,
            Title = r.Title,
            Description = r.Description,
            ProposalType = r.ProposalType,
            VotingMethod = r.VotingMethod,
            VotingThresholdPercent = r.VotingThresholdPercent,
            QuorumPercent = r.QuorumPercent,
            VotingStartUtc = r.VotingStartUtc,
            VotingEndUtc = r.VotingEndUtc,
            Status = r.Status,
            HasVoted = r.HasVoted,
            MyVote = r.MyVote,
            MyVoteWeight = r.MyVoteWeight,
            TimeRemaining = r.VotingEndUtc > DateTime.UtcNow
                ? r.VotingEndUtc - DateTime.UtcNow
                : TimeSpan.Zero
        }).ToList();
    }

    // Helper class for investor voting proposal query results
    private sealed class InvestorVotingProposalQueryRow
    {
        public Guid ProposalId { get; set; }
        public string FundId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string ProposalType { get; set; } = "";
        public string VotingMethod { get; set; } = "";
        public decimal VotingThresholdPercent { get; set; }
        public decimal QuorumPercent { get; set; }
        public DateTime VotingStartUtc { get; set; }
        public DateTime VotingEndUtc { get; set; }
        public string Status { get; set; } = "";
        public bool HasVoted { get; set; }
        public string? MyVote { get; set; }
        public decimal MyVoteWeight { get; set; }
    }

    // ──────────────────────────────────────────────
    //  NAV History
    // ──────────────────────────────────────────────

    public async Task<IReadOnlyList<NavHistoryEntryDto>> GetNavHistoryAsync(
        string fundId,
        NavHistoryQueryDto query,
        CancellationToken cancellationToken)
    {
        const string baseSql = """
            SELECT
                id                  as Id,
                fund_id             as FundId,
                calculation_date    as CalculationDate,
                status              as Status,
                total_assets        as TotalAssets,
                total_liabilities   as TotalLiabilities,
                outstanding_shares  as OutstandingShares,
                nav_per_share       as NavPerShare,
                calculated_at_utc   as CalculatedAtUtc
            FROM fund_balance.nav_calculation_runs
            WHERE fund_id = @FundId
            """;

        var parameters = new DynamicParameters();
        parameters.Add("FundId", fundId);

        var sql = new System.Text.StringBuilder(baseSql);

        if (query.FromDate.HasValue)
        {
            sql.Append(" AND calculation_date >= @FromDate");
            parameters.Add("FromDate", DateTime.SpecifyKind(query.FromDate.Value, DateTimeKind.Utc));
        }

        if (query.ToDate.HasValue)
        {
            // Make the end date exclusive (end of day + 1 day)
            var toDateExclusive = DateTime.SpecifyKind(query.ToDate.Value.Date, DateTimeKind.Utc).AddDays(1);
            sql.Append(" AND calculation_date < @ToDateExclusive");
            parameters.Add("ToDateExclusive", toDateExclusive);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var offset = (page - 1) * pageSize;

        sql.Append(" ORDER BY calculated_at_utc DESC");
        sql.Append(" LIMIT @PageSize OFFSET @Offset");
        parameters.Add("PageSize", pageSize);
        parameters.Add("Offset", offset);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<NavHistoryEntryDto>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<NavReportDataDto> GetNavReportDataAsync(
        string fundId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();

        // 1. Fetch fund metadata
        const string fundSql = """
            SELECT name, currency FROM fund_balance.fund_admin_summaries
            WHERE fund_id = @FundId AND is_deleted = false
            """;
        var fundMeta = await connection.QuerySingleOrDefaultAsync<(
            string Name, string Currency)>(
            new CommandDefinition(fundSql, new { FundId = fundId }, cancellationToken: cancellationToken));

        var fundName = fundMeta.Name ?? fundId;
        var currency = string.IsNullOrWhiteSpace(fundMeta.Currency) ? "VND" : fundMeta.Currency;

        // 2. Fetch NAV history (oldest first for trend; newest first for KPIs)
        const string navSql = """
            SELECT
                id, fund_id as FundId, calculation_date as CalculationDate,
                status as Status, total_assets as TotalAssets,
                total_liabilities as TotalLiabilities,
                outstanding_shares as OutstandingShares,
                nav_per_share as NavPerShare,
                calculated_at_utc as CalculatedAtUtc
            FROM fund_balance.nav_calculation_runs
            WHERE fund_id = @FundId
            """;
        var navQuery = new System.Text.StringBuilder(navSql);
        var navParams = new DynamicParameters();
        navParams.Add("FundId", fundId);

        var effectiveFrom = fromDate ?? DateTime.UtcNow.AddYears(-5);
        navQuery.Append(" AND calculation_date >= @FromDate");
        navParams.Add("FromDate", DateTime.SpecifyKind(effectiveFrom, DateTimeKind.Utc));

        if (toDate.HasValue)
        {
            navQuery.Append(" AND calculation_date <= @ToDate");
            navParams.Add("ToDate", DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc));
        }

        navQuery.Append(" ORDER BY calculation_date ASC");
        var allNavRows = (await connection.QueryAsync<NavHistoryEntryDto>(
            new CommandDefinition(navQuery.ToString(), navParams, cancellationToken: cancellationToken)))
            .ToList();

        if (allNavRows.Count == 0)
        {
            throw new InvalidOperationException($"No NAV history found for fund '{fundId}'.");
        }

        var latest = allNavRows[^1];
        var oldest = allNavRows[0];
        var priorNav = allNavRows.Count >= 2 ? allNavRows[^2] : latest;

        // 3. Fetch certificate movements for the period
        decimal issuedPeriod = 0;
        decimal redeemedPeriod = 0;
        if (allNavRows.Count >= 2)
        {
            var periodStart = oldest.CalculationDate.DateTime;
            var periodEnd = latest.CalculationDate.DateTime;
            const string certMovementSql = """
                SELECT
                    COALESCE(SUM(CASE WHEN type = 'Issuance' THEN units ELSE 0 END), 0) as Issued,
                    COALESCE(SUM(CASE WHEN type = 'Redemption' THEN units ELSE 0 END), 0) as Redeemed
                FROM fund_balance.certificate_movements
                WHERE fund_id = @FundId
                  AND occurred_at_utc >= @PeriodStart
                  AND occurred_at_utc <= @PeriodEnd
                """;
            var certMovements = await connection.QuerySingleOrDefaultAsync<(decimal Issued, decimal Redeemed)>(
                new CommandDefinition(certMovementSql, new
                {
                    FundId = fundId,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd
                }, cancellationToken: cancellationToken));
            issuedPeriod = certMovements.Issued;
            redeemedPeriod = certMovements.Redeemed;
        }

        // 4. Total outstanding certificates
        const string totalCertSql = """
            SELECT COALESCE(SUM(units_balance), 0)
            FROM fund_balance.investor_certificate_positions
            WHERE fund_id = @FundId
            """;
        var totalOutstanding = await connection.ExecuteScalarAsync<decimal>(
            new CommandDefinition(totalCertSql, new { FundId = fundId }, cancellationToken: cancellationToken));

        // 5. Compute KPIs
        var dayChangeAbsolute = latest.NavPerShare - priorNav.NavPerShare;
        var dayChangePercent = priorNav.NavPerShare != 0
            ? Math.Round(dayChangeAbsolute / priorNav.NavPerShare * 100m, 3)
            : 0m;

        // Inception return
        var returnSinceInception = oldest.NavPerShare != 0
            ? Math.Round((latest.NavPerShare - oldest.NavPerShare) / oldest.NavPerShare * 100m, 2)
            : 0m;

        var fundNav = latest.TotalAssets - latest.TotalLiabilities;

        var openingCert = totalOutstanding - issuedPeriod + redeemedPeriod;
        var netChange = issuedPeriod - redeemedPeriod;
        var netChangePct = openingCert != 0 ? Math.Round(netChange / openingCert * 100m, 2) : 0m;

        // Format helpers
        static string FormatVnd(decimal v) => v >= 1_000_000_000
            ? (v / 1_000_000_000).ToString("N1") + "B"
            : (v / 1_000_000).ToString("N2") + "M";
        static string FormatNum(decimal v) => v >= 1_000_000
            ? (v / 1_000_000).ToString("N2") + "M"
            : v.ToString("N0");

        var nowUtc = DateTime.UtcNow;
        var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz);

        // Build trend series (last 30 data points max)
        var trendPoints = allNavRows.Select(r => new NavTrendPointDto
        {
            Date = r.CalculationDate.DateTime,
            NavPerShare = r.NavPerShare
        }).ToList();
        var navTrendDates = trendPoints.Select(tp => tp.Date.ToString("dd-MMM")).ToList();
        var navTrendValues = trendPoints.Select(tp => tp.NavPerShare).ToList();

        // Asset allocation (simplified: use cash_pct from fund_admin_summaries for breakdown)
        const string cashPctSql = """
            SELECT cash_pct
            FROM fund_balance.fund_admin_summaries
            WHERE fund_id = @FundId AND is_deleted = false
            """;
        var cashPctResult = await connection.QuerySingleOrDefaultAsync<decimal?>(
            new CommandDefinition(cashPctSql, new { FundId = fundId }, cancellationToken: cancellationToken));

        decimal cashPct = cashPctResult ?? 0;
        // Real data may be more nuanced; this is a simplified allocation

        var liabilityLines = await LoadNavReportLiabilityLinesAsync(
            connection,
            fundId,
            latest.CalculationDate.DateTime,
            cancellationToken);

        return new NavReportDataDto
        {
            FundId = fundId,
            FundName = fundName,
            FundSubtitle = $"{fundId.ToUpperInvariant()} · Managed by Viet Capital Asset Management JSC",
            ValuationDate = $"{latest.CalculationDate:dd MMM yyyy (dddd)}",
            ReportRef = $"{fundId.ToUpperInvariant()}-NAV-{latest.CalculationDate:yyyy-MMdd}",
            GeneratedAt = $"{nowLocal:dd-MMM-yyyy HH:mm ICT}",
            Regulation = "Circular 98/2020/TT-BTC",
            NavPerCert = latest.NavPerShare,
            PriorNavPerCert = priorNav.NavPerShare,
            DayChangeAbsolute = dayChangeAbsolute,
            DayChangePercent = dayChangePercent,
            PriorDate = priorNav.CalculationDate.ToString("dd-MMM-yyyy"),
            ReturnSinceInception = returnSinceInception,
            InceptionDate = oldest.CalculationDate.ToString("dd-MMM-yyyy"),
            TotalAssets = latest.TotalAssets,
            TotalLiabilities = latest.TotalLiabilities,
            FundNav = fundNav,
            CertificatesOutstanding = totalOutstanding,
            CertificatesIssuedPeriod = issuedPeriod,
            CertificatesRedeemedPeriod = redeemedPeriod,
            NavTrend = trendPoints,
            AssetsFormatted = FormatVnd(latest.TotalAssets),
            LiabilitiesFormatted = FormatVnd(latest.TotalLiabilities),
            NavFormatted = FormatVnd(fundNav),
            CertificatesFormatted = FormatNum(totalOutstanding),
            CertificatesIssuedFormatted = FormatNum(issuedPeriod),
            CertificatesRedeemedFormatted = FormatNum(redeemedPeriod),
            NavPerCertFormatted = latest.NavPerShare.ToString("N2") + " " + currency,
            DayChangeAbsoluteFormatted = (dayChangeAbsolute >= 0 ? "+" : "") + dayChangeAbsolute.ToString("N2") + " " + currency,
            DayChangePercentFormatted = (dayChangePercent >= 0 ? "+" : "") + dayChangePercent.ToString("N3") + "%",
            ReturnSinceInceptionFormatted = (returnSinceInception >= 0 ? "+" : "") + returnSinceInception.ToString("N2") + "%",
            OpeningCertificates = openingCert,
            NetChangeCertificates = netChange,
            NetChangePercentFormatted = (netChange >= 0 ? "+" : "") + netChange.ToString("N0") + " (" + (netChangePct >= 0 ? "+" : "") + netChangePct.ToString("N2") + "%)",
            Auditor = "PwC Vietnam",
            Custodian = GetCustodianName(fundId),
            PricingSource = "HOSE / HNX official closing",
            IsPositiveDay = dayChangeAbsolute >= 0,
            AssetAllocationChartPct = [cashPct, 100 - cashPct - 1, 1],
            AssetAllocationLabels = ["Cash & Equiv.", "Listed Equities", "Other"],
            CertChartData = [openingCert, issuedPeriod, redeemedPeriod, totalOutstanding],
            CertChartLabels = ["Opening", "Issued", "Redeemed", "Closing"],
            NavTrendValues = navTrendValues,
            NavTrendDates = navTrendDates,
            LiabilityLines = liabilityLines,
        };
    }

    private async Task<List<NavReportLiabilityLineDto>> LoadNavReportLiabilityLinesAsync(
        NpgsqlConnection connection,
        string fundCode,
        DateTime asOfDate,
        CancellationToken cancellationToken)
    {
        var fundAggregateId = await ResolveFundAggregateIdAsync(connection, fundCode, cancellationToken);
        var endExclusive = DateTime.SpecifyKind(asOfDate.Date, DateTimeKind.Utc).AddDays(1);

        const string sql = """
            SELECT "LiabilityType" as LiabilityType,
                   SUM("Amount") as Amount
            FROM accounting."Liabilities"
            WHERE "FundId" = @FundId
              AND "AccruedDate" < @EndExclusive
              AND COALESCE("Status", '') <> 'Paid'
              AND COALESCE("IsDeleted", FALSE) = FALSE
            GROUP BY "LiabilityType"
            ORDER BY "LiabilityType"
            """;

        try
        {
            var rows = await connection.QueryAsync<(string LiabilityType, decimal Amount)>(
                new CommandDefinition(
                    sql,
                    new { FundId = fundAggregateId, EndExclusive = endExclusive },
                    cancellationToken: cancellationToken));

            return rows
                .Select(row => new NavReportLiabilityLineDto
                {
                    LiabilityType = row.LiabilityType,
                    DisplayName = MapLiabilityDisplayName(row.LiabilityType),
                    Amount = row.Amount,
                    Basis = MapLiabilityBasis(row.LiabilityType)
                })
                .ToList();
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            return new List<NavReportLiabilityLineDto>();
        }
    }

    private static async Task<Guid> ResolveFundAggregateIdAsync(
        NpgsqlConnection connection,
        string fundCode,
        CancellationToken cancellationToken)
    {
        const string navSql = """
            SELECT fund_aggregate_id
            FROM fund_balance.nav_calculation_runs
            WHERE fund_id = @FundCode
            ORDER BY calculation_date DESC
            LIMIT 1
            """;
        var aggId = await connection.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition(navSql, new { FundCode = fundCode }, cancellationToken: cancellationToken));
        if (aggId.HasValue && aggId.Value != Guid.Empty)
            return aggId.Value;

        try
        {
            const string fundSql = """
                SELECT "Id" FROM accounting."Funds" WHERE "Code" = @Code LIMIT 1
                """;
            var id = await connection.QuerySingleOrDefaultAsync<Guid?>(
                new CommandDefinition(fundSql, new { Code = fundCode }, cancellationToken: cancellationToken));
            if (id.HasValue && id.Value != Guid.Empty)
                return id.Value;
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
        }

        return StableGuidFromFundKey(fundCode);
    }

    private static Guid StableGuidFromFundKey(string key)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes("sfms-accounting-fund:" + key.ToUpperInvariant()));
        return new Guid(bytes);
    }

    private static string MapLiabilityDisplayName(string liabilityType) => liabilityType switch
    {
        "ManagementFee" => "Management fee payable",
        "CustodianFee" => "Custodian fee payable",
        "AdminFee" => "Fund administration fee payable",
        "AuditorFee" => "Auditor fees payable",
        "PerformanceFee" => "Performance fee payable (provisional)",
        "RedemptionPayable" => "Redemptions payable (T+3 pending)",
        "Tax" => "Tax provision",
        _ => "Other payables"
    };

    private static string MapLiabilityBasis(string liabilityType) => liabilityType switch
    {
        "ManagementFee" or "CustodianFee" => "Accrued daily",
        "AdminFee" => "Monthly billing",
        "AuditorFee" => "Quarterly accrual",
        "PerformanceFee" => "Provisional vs benchmark",
        "RedemptionPayable" => "T+3 settlement pending",
        _ => "Per fund policy"
    };

    private static string GetCustodianName(string fundId)
    {
        // TODO: in the future, read from fund configuration
        return "BIDV Securities";
    }

    // ──────────────────────────────────────────────
    //  NAV Report Management
    // ──────────────────────────────────────────────

    public async Task<NavReportDetailDto> CreateNavReportAsync(
        CreateNavReportRequestDto request,
        Guid createdBy,
        CancellationToken cancellationToken)
    {
        var reportData = await GetNavReportDataAsync(request.FundId, request.FromDate, request.ToDate, cancellationToken);
        var nowUtc = DateTime.UtcNow;
        var historyQuery = new NavHistoryQueryDto { FromDate = request.FromDate, ToDate = request.ToDate, Page = 1, PageSize = 10000 };
        var history = await GetNavHistoryAsync(request.FundId, historyQuery, cancellationToken);

        var html = NavExportHtmlRenderer.Render(reportData);
        var spreadsheetPreview = BuildSpreadsheetPreview(history);
        var artifacts = new List<NavReportArtifactRow>
        {
            new()
            {
                Format = "html",
                ContentType = "text/html; charset=utf-8",
                FileBytes = System.Text.Encoding.UTF8.GetBytes(html),
                PreviewJson = null,
            },
            new()
            {
                Format = "pdf",
                ContentType = "application/pdf",
                FileBytes = NavExportPdfRenderer.Render(request.FundId, reportData.FundName, request.FromDate, request.ToDate, history),
                PreviewJson = null,
            },
            new()
            {
                Format = "xlsx",
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                FileBytes = NavExportExcelRenderer.Render(request.FundId, reportData.FundName, history),
                PreviewJson = JsonSerializer.Serialize(spreadsheetPreview),
            },
        };

        const string insertSql = """
            INSERT INTO fund_balance.nav_reports (
                fund_id, fund_name, valuation_date, from_date, to_date, format, status,
                title, created_by, created_at_utc
            ) VALUES (
                @FundId, @FundName, @ValuationDate, @FromDate, @ToDate, @Format, 'Draft',
                @Title, @CreatedBy, @Now
            )
            RETURNING id, created_at_utc
            """;

        const string insertArtifactSql = """
            INSERT INTO fund_balance.nav_report_artifacts (
                report_id, format, content_type, file_bytes, preview_json, created_at_utc
            ) VALUES (
                @ReportId, @Format, @ContentType, @FileBytes, @PreviewJson, @Now
            )
            """;

        var valuationDate = reportData.NavTrend.Count > 0
            ? reportData.NavTrend[^1].Date
            : DateTime.UtcNow;

        var title = $"{reportData.FundName} — NAV Report — {valuationDate:dd MMM yyyy}";

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var result = await connection.QuerySingleAsync<(Guid Id, DateTime CreatedAtUtc)>(
            new CommandDefinition(insertSql, new
            {
                FundId = request.FundId,
                FundName = reportData.FundName,
                ValuationDate = valuationDate,
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                Format = "bundle",
                Title = title,
                CreatedBy = createdBy,
                Now = nowUtc
            }, transaction: transaction, cancellationToken: cancellationToken));

        foreach (var artifact in artifacts)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                insertArtifactSql,
                new
                {
                    ReportId = result.Id,
                    artifact.Format,
                    artifact.ContentType,
                    artifact.FileBytes,
                    artifact.PreviewJson,
                    Now = nowUtc,
                },
                transaction: transaction,
                cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);

        return new NavReportDetailDto
        {
            Id = result.Id,
            FundId = request.FundId,
            FundName = reportData.FundName,
            ValuationDate = valuationDate,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Format = "bundle",
            Status = "Draft",
            Title = title,
            CreatedBy = createdBy,
            CreatedAtUtc = nowUtc,
            AvailableFormats = artifacts.Select(static x => x.Format).ToList(),
            Artifacts = artifacts.Select(static x => new NavReportArtifactDto
            {
                Format = x.Format,
                ContentType = x.ContentType,
                HasPreview = !string.IsNullOrWhiteSpace(x.PreviewJson),
            }).ToList(),
            IsLegacySingleFormat = false,
        };
    }

    public async Task<NavReportDetailDto?> PublishNavReportAsync(
        Guid reportId,
        Guid publishedBy,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        const string updateSql = """
            UPDATE fund_balance.nav_reports
            SET status = 'Published', published_at_utc = @Now, published_by = @PublishedBy, updated_at_utc = @Now
            WHERE id = @ReportId AND status = 'Draft'
            """;

        await using var connection = _connectionFactory();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(updateSql, new { ReportId = reportId, PublishedBy = publishedBy, Now = nowUtc }, cancellationToken: cancellationToken));

        if (affected == 0) return null;

        var published = await GetNavReportByIdAsync(reportId, cancellationToken);
        if (published is not null)
        {
            await _navReportNotificationPublisher.PublishReportPublishedAsync(published, cancellationToken);
        }

        return published;
    }

    public async Task<NavReportsListResponseDto> GetNavReportsListAsync(
        string? fundId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var sql = new System.Text.StringBuilder("""
            SELECT
                id as Id, fund_id as FundId, fund_name as FundName, valuation_date::timestamp as ValuationDate,
                from_date::timestamp as FromDate, to_date::timestamp as ToDate, format as Format, status as Status,
                title as Title, created_by as CreatedBy, created_at_utc as CreatedAtUtc,
                published_at_utc as PublishedAtUtc, published_by as PublishedBy
            FROM fund_balance.nav_reports WHERE 1=1
            """);
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(fundId))
        {
            sql.Append(" AND fund_id = @FundId");
            parameters.Add("FundId", fundId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql.Append(" AND status = @Status");
            parameters.Add("Status", status);
        }

        var countParams = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(fundId)) { countParams.Add("FundId", fundId); }
        if (!string.IsNullOrWhiteSpace(status)) { countParams.Add("Status", status); }

        var totalSql = "SELECT COUNT(*) FROM fund_balance.nav_reports WHERE 1=1"
            + (!string.IsNullOrWhiteSpace(fundId) ? " AND fund_id = @FundId" : "")
            + (!string.IsNullOrWhiteSpace(status) ? " AND status = @Status" : "");

        var pg = Math.Max(1, page);
        var sz = Math.Clamp(pageSize, 1, 50);
        sql.Append(" ORDER BY created_at_utc DESC LIMIT @PageSize OFFSET @Offset");
        parameters.Add("PageSize", sz);
        parameters.Add("Offset", (pg - 1) * sz);

        await using var connection = _connectionFactory();
        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(totalSql, countParams, cancellationToken: cancellationToken));
        var masterRows = (await connection.QueryAsync<NavReportMasterRow>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: cancellationToken))).ToList();

        return new NavReportsListResponseDto
        {
            Items = await BuildNavReportSummariesAsync(connection, masterRows, cancellationToken),
            Total = total,
            Page = pg,
            PageSize = sz
        };
    }

    public async Task<NavReportDetailDto?> GetNavReportByIdAsync(
        Guid reportId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id as Id, fund_id as FundId, fund_name as FundName, valuation_date::timestamp as ValuationDate,
                from_date::timestamp as FromDate, to_date::timestamp as ToDate, format as Format, status as Status,
                title as Title, created_by as CreatedBy, created_at_utc as CreatedAtUtc,
                published_at_utc as PublishedAtUtc, published_by as PublishedBy,
                file_bytes as FileBytes, content_type as ContentType
            FROM fund_balance.nav_reports
            WHERE id = @ReportId
            """;

        await using var connection = _connectionFactory();
        var master = await connection.QuerySingleOrDefaultAsync<NavReportMasterRow>(
            new CommandDefinition(sql, new { ReportId = reportId }, cancellationToken: cancellationToken));
        return master is null
            ? null
            : await BuildNavReportDetailAsync(connection, master, cancellationToken);
    }

    public async Task<NavReportArtifactContentDto?> GetNavReportArtifactAsync(
        Guid reportId,
        string format,
        CancellationToken cancellationToken)
    {
        var normalizedFormat = NormalizeArtifactFormat(format);

        await using var connection = _connectionFactory();
        var report = await GetNavReportByIdAsync(reportId, cancellationToken);
        if (report is null)
        {
            return null;
        }

        const string artifactSql = """
            SELECT
                format as Format,
                content_type as ContentType,
                file_bytes as FileBytes,
                preview_json as PreviewJson
            FROM fund_balance.nav_report_artifacts
            WHERE report_id = @ReportId AND format = @Format
            """;

        var artifact = await connection.QuerySingleOrDefaultAsync<NavReportArtifactRow>(
            new CommandDefinition(artifactSql, new { ReportId = reportId, Format = normalizedFormat }, cancellationToken: cancellationToken));

        if (artifact is not null)
        {
            return new NavReportArtifactContentDto
            {
                FileBytes = artifact.FileBytes ?? [],
                ContentType = artifact.ContentType,
                Format = artifact.Format,
                SpreadsheetPreview = TryDeserializeSpreadsheetPreview(artifact.PreviewJson),
            };
        }

        if (!report.IsLegacySingleFormat || !string.Equals(report.Format, normalizedFormat, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        const string legacySql = """
            SELECT
                format as Format,
                content_type as ContentType,
                file_bytes as FileBytes
            FROM fund_balance.nav_reports
            WHERE id = @ReportId
            """;
        var legacy = await connection.QuerySingleOrDefaultAsync<NavReportArtifactRow>(
            new CommandDefinition(legacySql, new { ReportId = reportId }, cancellationToken: cancellationToken));

        return legacy is null || legacy.FileBytes is null
            ? null
            : new NavReportArtifactContentDto
            {
                FileBytes = legacy.FileBytes,
                ContentType = legacy.ContentType,
                Format = legacy.Format,
                SpreadsheetPreview = null,
            };
    }

    public async Task<NavReportDetailDto?> GetLatestPublishedNavReportAsync(
        string fundId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id as Id, fund_id as FundId, fund_name as FundName, valuation_date as ValuationDate,
                from_date as FromDate, to_date as ToDate, format as Format, status as Status,
                title as Title, created_by as CreatedBy, created_at_utc as CreatedAtUtc,
                published_at_utc as PublishedAtUtc, published_by as PublishedBy,
                file_bytes as FileBytes, content_type as ContentType
            FROM fund_balance.nav_reports
            WHERE fund_id = @FundId AND status = 'Published'
            ORDER BY published_at_utc DESC
            LIMIT 1
            """;

        await using var connection = _connectionFactory();
        var master = await connection.QuerySingleOrDefaultAsync<NavReportMasterRow>(
            new CommandDefinition(sql, new { FundId = fundId }, cancellationToken: cancellationToken));
        return master is null
            ? null
            : await BuildNavReportDetailAsync(connection, master, cancellationToken);
    }

    public async Task<ManagedReportDetailDto> CreateManagedReportAsync(
        CreateManagedReportRequestDto request,
        Guid createdBy,
        CancellationToken cancellationToken)
    {
        var normalizedReportType = NormalizeManagedReportType(request.ReportType);
        var normalizedTitle = NormalizeManagedReportTitle(request.Title);
        var normalizedSummary = NormalizeManagedReportSummary(request.Summary);
        var attachments = NormalizeManagedReportAttachments(request.Attachments);

        if (attachments.Count == 0)
        {
            throw new InvalidOperationException("At least one report attachment is required.");
        }

        const string insertReportSql = """
            INSERT INTO fund_balance.managed_reports (
                id, report_type, title, summary, status, created_by, created_at_utc, updated_at_utc
            ) VALUES (
                @Id, @ReportType, @Title, @Summary, @Status, @CreatedBy, @CreatedAtUtc, @CreatedAtUtc
            );
            """;

        const string insertAttachmentSql = """
            INSERT INTO fund_balance.managed_report_attachments (
                id, report_id, file_name, content_type, extension, file_size, file_bytes, created_at_utc
            ) VALUES (
                @Id, @ReportId, @FileName, @ContentType, @Extension, @FileSize, @FileBytes, @CreatedAtUtc
            );
            """;

        var reportId = Guid.NewGuid();
        var createdAtUtc = DateTime.UtcNow;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            insertReportSql,
            new
            {
                Id = reportId,
                ReportType = normalizedReportType,
                Title = normalizedTitle,
                Summary = normalizedSummary,
                Status = "Draft",
                CreatedBy = createdBy,
                CreatedAtUtc = createdAtUtc
            },
            tx,
            cancellationToken: cancellationToken));

        foreach (var attachment in attachments)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                insertAttachmentSql,
                new
                {
                    Id = Guid.NewGuid(),
                    ReportId = reportId,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.Extension,
                    attachment.FileSize,
                    attachment.FileBytes,
                    CreatedAtUtc = createdAtUtc
                },
                tx,
                cancellationToken: cancellationToken));
        }

        var created = await GetManagedReportByIdInternalAsync(connection, tx, reportId, publishedOnly: false, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return created ?? throw new InvalidOperationException("Created report could not be loaded.");
    }

    public async Task<ManagedReportDetailDto?> PublishManagedReportAsync(
        Guid reportId,
        Guid publishedBy,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE fund_balance.managed_reports
            SET status = 'Published',
                published_at_utc = @PublishedAtUtc,
                published_by = @PublishedBy,
                updated_at_utc = @PublishedAtUtc
            WHERE id = @ReportId AND status <> 'Published'
            """;

        await using var connection = _connectionFactory();
        var publishedAtUtc = DateTime.UtcNow;
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                ReportId = reportId,
                PublishedBy = publishedBy,
                PublishedAtUtc = publishedAtUtc
            },
            cancellationToken: cancellationToken));

        return await GetManagedReportByIdInternalAsync(connection, null, reportId, publishedOnly: false, cancellationToken);
    }

    public async Task<ManagedReportsListResponseDto> GetManagedReportsListAsync(
        string? reportType,
        string? status,
        int page,
        int pageSize,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var normalizedPage = page <= 0 ? 1 : page;
        var normalizedPageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var sql = new StringBuilder("""
            SELECT
                r.id as Id,
                r.report_type as ReportType,
                r.title as Title,
                r.summary as Summary,
                r.status as Status,
                r.published_at_utc as PublishedAtUtc,
                r.published_by as PublishedBy,
                r.created_by as CreatedBy,
                r.created_at_utc as CreatedAtUtc,
                COUNT(a.id)::int as AttachmentCount,
                COUNT(a.id) FILTER (WHERE lower(a.extension) IN ('.pdf', '.html'))::int as PreviewableAttachmentCount
            FROM fund_balance.managed_reports r
            LEFT JOIN fund_balance.managed_report_attachments a ON a.report_id = r.id
            """);
        var totalSql = new StringBuilder("""
            SELECT COUNT(*) FROM fund_balance.managed_reports r
            WHERE 1 = 1
            """);
        var parameters = new DynamicParameters();

        sql.AppendLine(" WHERE 1 = 1");
        if (publishedOnly)
        {
            sql.AppendLine(" AND r.status = 'Published'");
            totalSql.AppendLine("AND r.status = 'Published'");
        }

        var normalizedStatus = NormalizeManagedReportStatusFilter(status);
        if (!string.IsNullOrWhiteSpace(normalizedStatus))
        {
            sql.AppendLine(" AND r.status = @Status");
            totalSql.AppendLine("AND r.status = @Status");
            parameters.Add("Status", normalizedStatus);
        }

        var normalizedReportType = NormalizeManagedReportTypeFilter(reportType);
        if (!string.IsNullOrWhiteSpace(normalizedReportType))
        {
            sql.AppendLine(" AND r.report_type = @ReportType");
            totalSql.AppendLine("AND r.report_type = @ReportType");
            parameters.Add("ReportType", normalizedReportType);
        }

        sql.AppendLine(" GROUP BY r.id");
        sql.AppendLine(" ORDER BY COALESCE(r.published_at_utc, r.created_at_utc) DESC");
        sql.AppendLine(" LIMIT @PageSize OFFSET @Offset");
        parameters.Add("Offset", (normalizedPage - 1) * normalizedPageSize);
        parameters.Add("PageSize", normalizedPageSize);

        await using var connection = _connectionFactory();
        var items = (await connection.QueryAsync<ManagedReportRow>(new CommandDefinition(
            sql.ToString(),
            parameters,
            cancellationToken: cancellationToken))).ToList();

        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            totalSql.ToString(),
            parameters,
            cancellationToken: cancellationToken));

        return new ManagedReportsListResponseDto
        {
            Items = items.Select(BuildManagedReportSummary).ToList(),
            Total = total,
            Page = normalizedPage,
            PageSize = normalizedPageSize
        };
    }

    public async Task<ManagedReportDetailDto?> GetManagedReportByIdAsync(
        Guid reportId,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory();
        return await GetManagedReportByIdInternalAsync(connection, null, reportId, publishedOnly, cancellationToken);
    }

    public async Task<ManagedReportAttachmentContentDto?> GetManagedReportAttachmentAsync(
        Guid reportId,
        Guid attachmentId,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        if (publishedOnly)
        {
            var report = await GetManagedReportByIdAsync(reportId, publishedOnly: true, cancellationToken);
            if (report is null)
            {
                return null;
            }
        }

        const string sql = """
            SELECT
                id as Id,
                report_id as ReportId,
                file_name as FileName,
                content_type as ContentType,
                extension as Extension,
                file_size as FileSize,
                file_bytes as FileBytes,
                created_at_utc as CreatedAtUtc
            FROM fund_balance.managed_report_attachments
            WHERE report_id = @ReportId AND id = @AttachmentId
            """;

        await using var connection = _connectionFactory();
        var row = await connection.QuerySingleOrDefaultAsync<ManagedReportAttachmentRow>(new CommandDefinition(
            sql,
            new { ReportId = reportId, AttachmentId = attachmentId },
            cancellationToken: cancellationToken));

        return row is null || row.FileBytes is null
            ? null
            : new ManagedReportAttachmentContentDto
            {
                FileName = row.FileName,
                ContentType = row.ContentType,
                FileBytes = row.FileBytes,
                CanPreview = CanPreviewAttachment(row.Extension)
            };
    }

    private static string NormalizeArtifactFormat(string format)
    {
        var normalized = format.Trim().ToLowerInvariant();
        return normalized switch
        {
            "excel" => "xlsx",
            _ => normalized,
        };
    }

    private static NavReportSpreadsheetPreviewDto BuildSpreadsheetPreview(IReadOnlyList<NavHistoryEntryDto> history)
    {
        var columns = new[]
        {
            "Ngày",
            "Trạng thái",
            "Tổng tài sản",
            "Tổng nợ phải trả",
            "Cổ phần lưu hành",
            "NAV trên mỗi cổ phần",
        };

        var rows = history
            .Reverse()
            .Select(entry => (IReadOnlyList<string>)new[]
            {
                entry.CalculationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                entry.Status,
                entry.TotalAssets.ToString("#,##0.00", CultureInfo.InvariantCulture),
                entry.TotalLiabilities.ToString("#,##0.00", CultureInfo.InvariantCulture),
                entry.OutstandingShares.ToString("#,##0", CultureInfo.InvariantCulture),
                entry.NavPerShare.ToString("#,##0.000000", CultureInfo.InvariantCulture),
            })
            .ToList();

        return new NavReportSpreadsheetPreviewDto
        {
            SheetName = "Lịch sử NAV",
            Columns = columns,
            Rows = rows,
        };
    }

    private static NavReportSpreadsheetPreviewDto? TryDeserializeSpreadsheetPreview(string? previewJson)
    {
        if (string.IsNullOrWhiteSpace(previewJson))
        {
            return null;
        }

        return JsonSerializer.Deserialize<NavReportSpreadsheetPreviewDto>(previewJson);
    }

    private static async Task<IReadOnlyList<NavReportSummaryDto>> BuildNavReportSummariesAsync(
        NpgsqlConnection connection,
        IReadOnlyList<NavReportMasterRow> masters,
        CancellationToken cancellationToken)
    {
        if (masters.Count == 0)
        {
            return [];
        }

        var artifactsByReport = await GetArtifactRowsByReportIdAsync(connection, masters.Select(static x => x.Id).ToArray(), cancellationToken);

        return masters.Select(master => BuildNavReportSummary(master, artifactsByReport)).ToList();
    }

    private static async Task<NavReportDetailDto> BuildNavReportDetailAsync(
        NpgsqlConnection connection,
        NavReportMasterRow master,
        CancellationToken cancellationToken)
    {
        var artifactsByReport = await GetArtifactRowsByReportIdAsync(connection, [master.Id], cancellationToken);
        var summary = BuildNavReportSummary(master, artifactsByReport);
        var artifacts = GetArtifactDtos(master, artifactsByReport);

        return new NavReportDetailDto
        {
            Id = summary.Id,
            FundId = summary.FundId,
            FundName = summary.FundName,
            ValuationDate = summary.ValuationDate,
            FromDate = summary.FromDate,
            ToDate = summary.ToDate,
            Format = summary.Format,
            Status = summary.Status,
            Title = summary.Title,
            CreatedBy = summary.CreatedBy,
            CreatedAtUtc = summary.CreatedAtUtc,
            PublishedAtUtc = summary.PublishedAtUtc,
            PublishedBy = summary.PublishedBy,
            AvailableFormats = summary.AvailableFormats,
            IsLegacySingleFormat = summary.IsLegacySingleFormat,
            Artifacts = artifacts,
        };
    }

    private static NavReportSummaryDto BuildNavReportSummary(
        NavReportMasterRow master,
        IReadOnlyDictionary<Guid, IReadOnlyList<NavReportArtifactRow>> artifactsByReport)
    {
        var formats = GetAvailableFormats(master, artifactsByReport);

        return new NavReportSummaryDto
        {
            Id = master.Id,
            FundId = master.FundId,
            FundName = master.FundName,
            ValuationDate = master.ValuationDate,
            FromDate = master.FromDate,
            ToDate = master.ToDate,
            Format = master.Format,
            Status = master.Status,
            Title = master.Title,
            CreatedBy = master.CreatedBy,
            CreatedAtUtc = master.CreatedAtUtc,
            PublishedAtUtc = master.PublishedAtUtc,
            PublishedBy = master.PublishedBy,
            AvailableFormats = formats,
            IsLegacySingleFormat = !artifactsByReport.ContainsKey(master.Id),
        };
    }

    private static IReadOnlyList<string> GetAvailableFormats(
        NavReportMasterRow master,
        IReadOnlyDictionary<Guid, IReadOnlyList<NavReportArtifactRow>> artifactsByReport)
    {
        if (artifactsByReport.TryGetValue(master.Id, out var artifacts))
        {
            return artifacts.Select(static x => x.Format).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        return [NormalizeArtifactFormat(master.Format)];
    }

    private static IReadOnlyList<NavReportArtifactDto> GetArtifactDtos(
        NavReportMasterRow master,
        IReadOnlyDictionary<Guid, IReadOnlyList<NavReportArtifactRow>> artifactsByReport)
    {
        if (artifactsByReport.TryGetValue(master.Id, out var artifacts))
        {
            return artifacts.Select(static x => new NavReportArtifactDto
            {
                Format = x.Format,
                ContentType = x.ContentType,
                HasPreview = !string.IsNullOrWhiteSpace(x.PreviewJson),
            }).ToList();
        }

        return master.FileBytes is null
            ? []
            : [
                new NavReportArtifactDto
                {
                    Format = NormalizeArtifactFormat(master.Format),
                    ContentType = master.ContentType ?? "application/octet-stream",
                    HasPreview = false,
                },
            ];
    }

    private static string NormalizeManagedReportTitle(string title)
    {
        var normalized = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Report title is required.");
        }

        return normalized.Length <= 255 ? normalized : normalized[..255];
    }

    private static string? NormalizeManagedReportSummary(string? summary)
    {
        var normalized = summary?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        return normalized.Length <= 4000 ? normalized : normalized[..4000];
    }

    private static IReadOnlyList<(string FileName, string ContentType, string Extension, long FileSize, byte[] FileBytes)> NormalizeManagedReportAttachments(
        IReadOnlyList<CreateManagedReportAttachmentDto> attachments)
    {
        var normalized = new List<(string FileName, string ContentType, string Extension, long FileSize, byte[] FileBytes)>(attachments.Count);

        foreach (var attachment in attachments)
        {
            var fileName = Path.GetFileName(attachment.FileName?.Trim() ?? string.Empty);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new InvalidOperationException("Attachment file name is required.");
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!IsSupportedManagedReportExtension(extension))
            {
                throw new InvalidOperationException($"Unsupported report attachment type '{extension}'.");
            }

            if (attachment.FileBytes.Length == 0)
            {
                throw new InvalidOperationException($"Attachment '{fileName}' is empty.");
            }

            var contentType = string.IsNullOrWhiteSpace(attachment.ContentType)
                ? GuessManagedReportContentType(extension)
                : attachment.ContentType.Trim();

            normalized.Add((fileName, contentType, extension, attachment.FileBytes.LongLength, attachment.FileBytes));
        }

        return normalized;
    }

    private static bool IsSupportedManagedReportExtension(string extension)
    {
        return extension is ".pdf" or ".docx" or ".xlsx" or ".html" or ".csv";
    }

    private static bool CanPreviewAttachment(string extension)
    {
        return extension is ".pdf" or ".html";
    }

    private static string GuessManagedReportContentType(string extension)
    {
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".html" => "text/html; charset=utf-8",
            ".csv" => "text/csv; charset=utf-8",
            _ => "application/octet-stream",
        };
    }

    private static ManagedReportSummaryDto BuildManagedReportSummary(ManagedReportRow row)
    {
        return new ManagedReportSummaryDto
        {
            Id = row.Id,
            ReportType = row.ReportType,
            Title = row.Title,
            Summary = row.Summary,
            CreatedBy = row.CreatedBy,
            CreatedAtUtc = row.CreatedAtUtc,
            Status = row.Status,
            PublishedAtUtc = row.PublishedAtUtc,
            PublishedBy = row.PublishedBy,
            AttachmentCount = row.AttachmentCount,
            PreviewableAttachmentCount = row.PreviewableAttachmentCount
        };
    }

    private static async Task<ManagedReportDetailDto?> GetManagedReportByIdInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid reportId,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var reportSql = new StringBuilder("""
            SELECT
                r.id as Id,
                r.report_type as ReportType,
                r.title as Title,
                r.summary as Summary,
                r.status as Status,
                r.published_at_utc as PublishedAtUtc,
                r.published_by as PublishedBy,
                r.created_by as CreatedBy,
                r.created_at_utc as CreatedAtUtc,
                COUNT(a.id)::int as AttachmentCount,
                COUNT(a.id) FILTER (WHERE lower(a.extension) IN ('.pdf', '.html'))::int as PreviewableAttachmentCount
            FROM fund_balance.managed_reports r
            LEFT JOIN fund_balance.managed_report_attachments a ON a.report_id = r.id
            """);
        reportSql.AppendLine(" WHERE r.id = @ReportId");
        if (publishedOnly)
        {
            reportSql.AppendLine(" AND r.status = 'Published'");
        }
        reportSql.AppendLine(" GROUP BY r.id");

        const string attachmentSql = """
            SELECT
                id as Id,
                report_id as ReportId,
                file_name as FileName,
                content_type as ContentType,
                extension as Extension,
                file_size as FileSize,
                created_at_utc as CreatedAtUtc
            FROM fund_balance.managed_report_attachments
            WHERE report_id = @ReportId
            ORDER BY created_at_utc ASC, file_name ASC
            """;

        var report = await connection.QuerySingleOrDefaultAsync<ManagedReportRow>(new CommandDefinition(
            reportSql.ToString(),
            new { ReportId = reportId },
            transaction,
            cancellationToken: cancellationToken));

        if (report is null)
        {
            return null;
        }

        var attachments = (await connection.QueryAsync<ManagedReportAttachmentRow>(new CommandDefinition(
            attachmentSql,
            new { ReportId = reportId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        return new ManagedReportDetailDto
        {
            Id = report.Id,
            ReportType = report.ReportType,
            Title = report.Title,
            Summary = report.Summary,
            CreatedBy = report.CreatedBy,
            CreatedAtUtc = report.CreatedAtUtc,
            Status = report.Status,
            PublishedAtUtc = report.PublishedAtUtc,
            PublishedBy = report.PublishedBy,
            AttachmentCount = report.AttachmentCount,
            PreviewableAttachmentCount = report.PreviewableAttachmentCount,
            Attachments = attachments.Select(row => new ManagedReportAttachmentDto
            {
                Id = row.Id,
                FileName = row.FileName,
                ContentType = row.ContentType,
                Extension = row.Extension,
                FileSize = row.FileSize,
                CanPreview = CanPreviewAttachment(row.Extension),
                PreviewKind = CanPreviewAttachment(row.Extension) ? row.Extension.TrimStart('.') : null,
                CreatedAtUtc = row.CreatedAtUtc
            }).ToList()
        };
    }

    private static string NormalizeManagedReportType(string reportType)
    {
        var normalized = reportType?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Report type is required.");
        }

        return normalized.Length <= 100 ? normalized : normalized[..100];
    }

    private static string? NormalizeManagedReportTypeFilter(string? reportType)
    {
        var normalized = reportType?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static string? NormalizeManagedReportStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        return status.Trim() switch
        {
            "Draft" => "Draft",
            "Published" => "Published",
            _ => throw new InvalidOperationException($"Unsupported report status '{status}'.")
        };
    }

    private static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<NavReportArtifactRow>>> GetArtifactRowsByReportIdAsync(
        NpgsqlConnection connection,
        Guid[] reportIds,
        CancellationToken cancellationToken)
    {
        if (reportIds.Length == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<NavReportArtifactRow>>();
        }

        const string sql = """
            SELECT
                report_id as ReportId,
                format as Format,
                content_type as ContentType,
                file_bytes as FileBytes,
                preview_json as PreviewJson
            FROM fund_balance.nav_report_artifacts
            WHERE report_id = ANY(@ReportIds)
            ORDER BY created_at_utc ASC
            """;

        var rows = await connection.QueryAsync<(Guid ReportId, string Format, string ContentType, byte[]? FileBytes, string? PreviewJson)>(
            new CommandDefinition(sql, new { ReportIds = reportIds }, cancellationToken: cancellationToken));

        return rows
            .GroupBy(static x => x.ReportId)
            .ToDictionary(
                static g => g.Key,
                static g => (IReadOnlyList<NavReportArtifactRow>)g.Select(row => new NavReportArtifactRow
                {
                    Format = row.Format,
                    ContentType = row.ContentType,
                    FileBytes = row.FileBytes,
                    PreviewJson = row.PreviewJson,
                }).ToList());
    }

    public async Task<FundFlowAnalyticsDto> GetFundFlowAnalyticsAsync(
        string fundId,
        CancellationToken cancellationToken)
    {
        const string breakdownSql = """
            SELECT
                created_at::date                    as Date,
                COALESCE(SUM(CASE WHEN type = 'Subscription' THEN amount ELSE 0 END), 0) as Subscriptions,
                COALESCE(SUM(CASE WHEN type = 'Redemption' THEN amount ELSE 0 END), 0)   as Redemptions,
                COALESCE(SUM(CASE WHEN type = 'Subscription' THEN amount ELSE 0 END), 0)
                    - COALESCE(SUM(CASE WHEN type = 'Redemption' THEN amount ELSE 0 END), 0) as NetFlow
            FROM fund_balance.fund_flows
            WHERE fund_id = @FundId
              AND created_at >= @YearStart
            GROUP BY created_at::date
            ORDER BY created_at::date
            """;

        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var weekStart = now.AddDays(-(int)now.DayOfWeek).Date;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var yearStart = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await using var connection = _connectionFactory();

        var dailyRows = (await connection.QueryAsync<DailyFlowPointQueryRow>(
            new CommandDefinition(breakdownSql, new { FundId = fundId, YearStart = yearStart },
                cancellationToken: cancellationToken)))
            .ToList();

        var todayNetFlow = dailyRows
            .Where(r => r.Date == DateOnly.FromDateTime(todayStart))
            .Sum(r => r.NetFlow);

        var weekNetFlow = dailyRows
            .Where(r => r.Date >= DateOnly.FromDateTime(weekStart))
            .Sum(r => r.NetFlow);

        var monthNetFlow = dailyRows
            .Where(r => r.Date >= DateOnly.FromDateTime(monthStart))
            .Sum(r => r.NetFlow);

        var ytdNetFlow = dailyRows.Sum(r => r.NetFlow);

        return new FundFlowAnalyticsDto
        {
            FundId = fundId,
            TodayNetFlow = todayNetFlow,
            WeekNetFlow = weekNetFlow,
            MonthNetFlow = monthNetFlow,
            YtdNetFlow = ytdNetFlow,
            DailyBreakdown = dailyRows.Select(r => new DailyFlowPointDto
            {
                Date = r.Date,
                Subscriptions = r.Subscriptions,
                Redemptions = r.Redemptions,
                NetFlow = r.NetFlow
            }).ToList()
        };
    }

    private sealed class DailyFlowPointQueryRow
    {
        public DateOnly Date { get; set; }
        public decimal Subscriptions { get; set; }
        public decimal Redemptions { get; set; }
        public decimal NetFlow { get; set; }
    }

    public async Task<IReadOnlyList<DashboardChartDataPointDto>> GetAdminDashboardChartAsync(
        int months,
        CancellationToken cancellationToken)
    {
        var startDate = DateTime.UtcNow.AddMonths(-months).Date;

        await using var connection = _connectionFactory();
        try
        {
            // Match fund summary metrics: latest completed NAV run per fund/day using net assets.
            const string sql = """
                WITH latest_daily_runs AS (
                    SELECT DISTINCT ON (fund_id, calculation_date::date)
                        calculation_date::date AS date,
                        fund_id,
                        total_assets,
                        calculated_at_utc
                    FROM fund_balance.nav_calculation_runs
                    WHERE calculation_date >= @StartDate
                      AND lower(trim(coalesce(status, ''))) = 'completed'
                    ORDER BY fund_id, calculation_date::date, calculated_at_utc DESC
                )
                SELECT
                    date AS Date,
                    SUM(total_assets) AS TotalAum
                FROM latest_daily_runs
                GROUP BY date
                ORDER BY date ASC
                """;

            var rows = await connection.QueryAsync<DashboardChartDataPointDto>(
                new CommandDefinition(sql, new { StartDate = startDate }, cancellationToken: cancellationToken));

            var chart = rows.ToList();
            if (chart.Count > 0)
                return chart;
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            // Fall through to a summary-based snapshot when NAV history is not available yet.
        }

        const string fallbackSql = """
            SELECT
                COALESCE(nav_date, CURRENT_DATE)::date AS Date,
                SUM(aum) AS TotalAum
            FROM fund_balance.fund_admin_summaries
            WHERE is_deleted = false
              AND lower(status) = 'active'
            GROUP BY COALESCE(nav_date, CURRENT_DATE)::date
            ORDER BY Date ASC
            """;

        var fallbackRows = await connection.QueryAsync<DashboardChartDataPointDto>(
            new CommandDefinition(fallbackSql, cancellationToken: cancellationToken));

        var fallbackChart = fallbackRows.ToList();
        if (fallbackChart.Count > 0)
            return fallbackChart;

        return Array.Empty<DashboardChartDataPointDto>();
    }

    private Task SyncCertificateMoneyFlowForRequestAsync(
        AdminCertificateRequestDto request,
        Guid actorId,
        string? referenceId,
        CancellationToken cancellationToken) =>
        SyncCertificateMoneyFlowAsync(
            request.FundId,
            $"certificate-request:{request.RequestId}",
            request.Type,
            request.Amount,
            request.Currency,
            request.InvestorId,
            referenceId ?? request.ReferenceId,
            actorId.ToString(),
            cancellationToken);

    private Task SyncCertificateMoneyFlowAsync(
        string fundId,
        string settlementKey,
        CertificateMovementType movementType,
        decimal amount,
        string currency,
        Guid investorId,
        string? referenceId,
        string actor,
        CancellationToken cancellationToken) =>
        _tradingMoneyFlowClient.RecordCertificateSettlementAsync(
            fundId,
            settlementKey,
            movementType,
            amount,
            currency,
            investorId,
            referenceId,
            actor,
            cancellationToken);
}


