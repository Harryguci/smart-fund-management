using Dapper;
using FundBalanceService.Api;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Options;
using Microsoft.Extensions.Options;
using Npgsql;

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

    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly CertificateLedgerOptions _ledgerOptions;

    public DapperFundReadRepository(
        Func<NpgsqlConnection> connectionFactory,
        IOptions<CertificateLedgerOptions> ledgerOptions)
    {
        _connectionFactory = connectionFactory;
        _ledgerOptions = ledgerOptions.Value;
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
                occurred_at_utc TIMESTAMPTZ NOT NULL,
                credited_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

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
            """;

        await using var connection = connectionFactory();
        await connection.ExecuteAsync(sql);
    }

    public async Task<IReadOnlyList<FundSummaryDto>> GetFundSummariesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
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
                status       as Status
            from fund_balance.fund_admin_summaries
            where is_deleted = false
            order by fund_id
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<FundSummaryDto>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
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
        const string sql = """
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

        return await connection.QuerySingleOrDefaultAsync<FundDetailsDto>(
            new CommandDefinition(
                sql,
                new { fundId, includeDeleted },
                transaction,
                cancellationToken: cancellationToken));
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
        string fundId,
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
            where investor_id = @investorId and fund_id = @fundId
            order by occurred_at_utc desc, movement_id desc
            limit @limit offset @offset
            """;

        var normalizedPage = Math.Max(1, page);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (normalizedPage - 1) * normalizedPageSize;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(
                sql,
                new { investorId, fundId, limit = normalizedPageSize, offset },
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

        await connection.ExecuteAsync(
            new CommandDefinition(markExecutedSql, new { requestId, movementId = movement.MovementId, note }, tx, cancellationToken: cancellationToken));

        var updated = await GetCertificateRequestByIdInternalAsync(connection, tx, requestId, cancellationToken);
        await tx.CommitAsync(cancellationToken);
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

        return await GetCertificateRequestByIdAsync(requestId, cancellationToken);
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

        return await connection.QuerySingleAsync<InvestorCertificateMovementDto>(
            new CommandDefinition(selectByIdempotencySql, new { idempotencyKey }, transaction, cancellationToken: cancellationToken));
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
        // TODO: Implement vote casting with proper validation
        // This is a placeholder implementation
        throw new NotImplementedException("CastVoteAsync not implemented yet.");
    }

    public async Task<InvestorVoteDto?> GetInvestorVoteAsync(
        Guid proposalId,
        Guid investorId,
        CancellationToken cancellationToken)
    {
        // TODO: Implement getting investor's vote
        // This is a placeholder implementation
        throw new NotImplementedException("GetInvestorVoteAsync not implemented yet.");
    }

    // Placeholder implementations for other voting methods
    public async Task<VotingProposalDto?> CloseVotingProposalAsync(
        Guid proposalId, Guid closerId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("CloseVotingProposalAsync not implemented yet.");
    }

    public async Task<VotingProposalResultDto?> GetVotingProposalResultsAsync(
        Guid proposalId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("GetVotingProposalResultsAsync not implemented yet.");
    }

    public async Task<IReadOnlyList<VoteDto>> GetVotingProposalVotesAsync(
        Guid proposalId, VotesQuery query, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("GetVotingProposalVotesAsync not implemented yet.");
    }

    public async Task<InvestorMeetingDto> CreateInvestorMeetingAsync(
        InvestorMeetingCreateDto request, Guid organizerId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("CreateInvestorMeetingAsync not implemented yet.");
    }

    public async Task<IReadOnlyList<InvestorMeetingDto>> GetInvestorMeetingsAsync(
        InvestorMeetingsQuery query, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("GetInvestorMeetingsAsync not implemented yet.");
    }

    public async Task<MeetingAttendanceDto?> UpdateMeetingAttendanceAsync(
        Guid meetingId, MeetingAttendanceUpdateDto request, Guid updatedBy, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("UpdateMeetingAttendanceAsync not implemented yet.");
    }

    public async Task<IReadOnlyList<InvestorVotingProposalDto>> GetInvestorVotingProposalsAsync(
        Guid investorId, InvestorVotingProposalsQuery query, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("GetInvestorVotingProposalsAsync not implemented yet.");
    }
}

