using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal sealed class DapperAlertRepository : IAlertRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperAlertRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<AlertRule>> GetAlertRulesAsync(string? symbol, CancellationToken ct)
    {
        const string sql = """
            select
                rule_id as RuleId,
                symbol as Symbol,
                condition as Condition,
                threshold as Threshold,
                cooldown_seconds as CooldownSeconds,
                severity as Severity,
                is_active as IsActive,
                created_at as CreatedAt
            from market_data.market_alert_rules
            where (@symbol is null or symbol = @symbol)
            order by created_at desc
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<AlertRule>(
            new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<AlertRule>> GetActiveRulesForSymbolAsync(string symbol, CancellationToken ct)
    {
        const string sql = """
            select
                rule_id as RuleId,
                symbol as Symbol,
                condition as Condition,
                threshold as Threshold,
                cooldown_seconds as CooldownSeconds,
                severity as Severity,
                is_active as IsActive,
                created_at as CreatedAt
            from market_data.market_alert_rules
            where symbol = @symbol and is_active = true
            order by created_at desc
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<AlertRule>(
            new CommandDefinition(sql, new { symbol }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task UpsertRuleAsync(AlertRule rule, CancellationToken ct)
    {
        const string sql = """
            insert into market_data.market_alert_rules
              (rule_id, symbol, condition, threshold, cooldown_seconds, severity, is_active)
            values
              (@ruleId, @symbol, @condition, @threshold, @cooldownSeconds, @severity, @isActive)
            on conflict (rule_id)
            do update set symbol = excluded.symbol,
                          condition = excluded.condition,
                          threshold = excluded.threshold,
                          cooldown_seconds = excluded.cooldown_seconds,
                          severity = excluded.severity,
                          is_active = excluded.is_active
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    ruleId = rule.RuleId,
                    symbol = rule.Symbol,
                    condition = rule.Condition,
                    threshold = rule.Threshold,
                    cooldownSeconds = rule.CooldownSeconds,
                    severity = rule.Severity,
                    isActive = rule.IsActive
                },
                cancellationToken: ct));
    }

    public async Task DeleteRuleAsync(string ruleId, CancellationToken ct)
    {
        const string sql = """
            delete from market_data.market_alert_rules
            where rule_id = @ruleId
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(sql, new { ruleId }, cancellationToken: ct));
    }

    public async Task InsertEventAsync(AlertEvent evt, CancellationToken ct)
    {
        const string sql = """
            insert into market_data.market_alert_events
              (rule_id, symbol, condition, threshold, trigger_price, severity, triggered_at, ingest_id)
            values
              (@ruleId, @symbol, @condition, @threshold, @triggerPrice, @severity, @triggeredAt, @ingestId)
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    ruleId = evt.RuleId,
                    symbol = evt.Symbol,
                    condition = evt.Condition,
                    threshold = evt.Threshold,
                    triggerPrice = evt.TriggerPrice,
                    severity = evt.Severity,
                    triggeredAt = evt.TriggeredAt,
                    ingestId = evt.IngestId
                },
                cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AlertEvent>> GetEventsAsync(string? symbol, int limit, CancellationToken ct)
    {
        const string sql = """
            select
                id as Id,
                rule_id as RuleId,
                symbol as Symbol,
                condition as Condition,
                threshold as Threshold,
                trigger_price as TriggerPrice,
                severity as Severity,
                triggered_at as TriggeredAt,
                ingest_id as IngestId
            from market_data.market_alert_events
            where (@symbol is null or symbol = @symbol)
            order by triggered_at desc
            limit @limit
            """;

        limit = Math.Clamp(limit, 1, 10_000);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<AlertEvent>(
            new CommandDefinition(sql, new { symbol, limit }, cancellationToken: ct));
        return rows.ToList();
    }
}

