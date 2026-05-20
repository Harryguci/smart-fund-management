using System.Text;
using ComplianceService.Api.Contracts;
using Dapper;
using Npgsql;

namespace ComplianceService.Api.Infrastructure;

internal sealed class DapperComplianceBreachRepository : IComplianceBreachRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly IComplianceNotificationPublisher _notificationPublisher;

    public DapperComplianceBreachRepository(
        Func<NpgsqlConnection> connectionFactory,
        IComplianceNotificationPublisher notificationPublisher)
    {
        _connectionFactory = connectionFactory;
        _notificationPublisher = notificationPublisher;
    }

    public async Task<IReadOnlyList<ComplianceBreachDto>> GetBreachesAsync(
        ComplianceBreachFiltersDto filters,
        CancellationToken cancellationToken)
    {
        var sql = new StringBuilder(
            """
            select
                id                 as Id,
                fund_id            as FundId,
                fund_name          as FundName,
                rule_code          as RuleCode,
                rule_description   as RuleDescription,
                severity           as Severity,
                status             as Status,
                opened_at          as OpenedAt,
                last_updated_at    as LastUpdatedAt,
                metric_name        as MetricName,
                metric_value       as MetricValue,
                limit_value        as LimitValue,
                currency           as Currency
            from compliance_breaches
            where 1 = 1
            """);

        var parameters = new DynamicParameters();

        if (filters.Status is not null)
        {
            sql.Append(" and status = @status");
            parameters.Add("status", filters.Status.ToString()?.ToLowerInvariant());
        }

        if (filters.Severity is not null)
        {
            sql.Append(" and severity = @severity");
            parameters.Add("severity", filters.Severity.ToString()?.ToLowerInvariant());
        }

        if (!string.IsNullOrWhiteSpace(filters.FundId))
        {
            sql.Append(" and fund_id = @fundId");
            parameters.Add("fundId", filters.FundId);
        }

        if (!string.IsNullOrWhiteSpace(filters.RuleCode))
        {
            sql.Append(" and rule_code = @ruleCode");
            parameters.Add("ruleCode", filters.RuleCode);
        }

        sql.Append(" order by opened_at desc");

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<ComplianceBreachDto>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task ApplyActionAsync(
        Guid breachId,
        ComplianceActionRequestDto request,
        string performedByUserId,
        CancellationToken cancellationToken)
    {
        const string insertActionSql = """
            insert into compliance_actions (
                id,
                breach_id,
                action_type,
                comment,
                performed_by_user_id,
                performed_at
            )
            values (
                @id,
                @breachId,
                @actionType,
                @comment,
                @performedByUserId,
                @performedAt
            );
            """;

        const string updateBreachSql = """
            update compliance_breaches
            set status = @status,
                last_updated_at = @performedAt
            where id = @breachId;
            """;

        await using var connection = _connectionFactory();
        await connection.OpenAsync(cancellationToken);

        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        var performedAt = DateTimeOffset.UtcNow;
        var actionId = Guid.NewGuid();
        var statusString = request.Action switch
        {
            ComplianceActionTypeDto.Approve => "approved",
            ComplianceActionTypeDto.Reject => "rejected",
            ComplianceActionTypeDto.Investigating => "investigating",
            _ => "open"
        };

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertActionSql,
                new
                {
                    id = actionId,
                    breachId,
                    actionType = request.Action.ToString().ToLowerInvariant(),
                    comment = request.Comment,
                    performedByUserId,
                    performedAt
                },
                transaction: tx,
                cancellationToken: cancellationToken));

        var rowsAffected = await connection.ExecuteAsync(
            new CommandDefinition(
                updateBreachSql,
                new { breachId, status = statusString, performedAt },
                transaction: tx,
                cancellationToken: cancellationToken));

        if (rowsAffected == 0)
        {
            await tx.RollbackAsync(cancellationToken);
            throw new InvalidOperationException($"Compliance breach {breachId} not found.");
        }

        await tx.CommitAsync(cancellationToken);

        if (request.Action is ComplianceActionTypeDto.Approve or ComplianceActionTypeDto.Reject)
        {
            await _notificationPublisher.PublishReviewCompletedAsync(
                breachId,
                statusString,
                request.Comment,
                cancellationToken);
        }
    }

    public async Task<Guid> CreateBreachAsync(
        CreateComplianceBreachDto breach,
        CancellationToken cancellationToken)
    {
        const string insertSql = """
            insert into compliance_breaches (
                id,
                fund_id,
                fund_name,
                rule_code,
                rule_description,
                severity,
                status,
                opened_at,
                last_updated_at,
                metric_name,
                metric_value,
                limit_value,
                currency
            )
            values (
                @id,
                @fundId,
                @fundName,
                @ruleCode,
                @ruleDescription,
                @severity,
                @status,
                @openedAt,
                @lastUpdatedAt,
                @metricName,
                @metricValue,
                @limitValue,
                @currency
            );
            """;

        var breachId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                insertSql,
                new
                {
                    id = breachId,
                    fundId = breach.FundId,
                    fundName = breach.FundName,
                    ruleCode = breach.RuleCode,
                    ruleDescription = breach.RuleDescription,
                    severity = breach.Severity.ToString().ToLowerInvariant(),
                    status = "open",
                    openedAt = now,
                    lastUpdatedAt = now,
                    metricName = breach.MetricName,
                    metricValue = breach.MetricValue,
                    limitValue = breach.LimitValue,
                    currency = breach.Currency,
                },
                cancellationToken: cancellationToken));

        return breachId;
    }
}

