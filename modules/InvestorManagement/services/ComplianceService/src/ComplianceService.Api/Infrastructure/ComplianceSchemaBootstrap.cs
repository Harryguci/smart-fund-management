using Dapper;
using Npgsql;

namespace ComplianceService.Api.Infrastructure;

internal static class ComplianceSchemaBootstrap
{
    private const string BootstrapSql = """
        CREATE SCHEMA IF NOT EXISTS compliance;

        CREATE TABLE IF NOT EXISTS compliance.compliance_breaches (
            id UUID PRIMARY KEY,
            fund_id TEXT NOT NULL,
            fund_name TEXT NOT NULL,
            rule_code TEXT NOT NULL,
            rule_description TEXT NOT NULL,
            severity TEXT NOT NULL,
            status TEXT NOT NULL DEFAULT 'open',
            opened_at TIMESTAMPTZ NOT NULL,
            last_updated_at TIMESTAMPTZ NOT NULL,
            metric_name TEXT NOT NULL,
            metric_value NUMERIC NOT NULL,
            limit_value NUMERIC NOT NULL,
            currency TEXT
        );

        CREATE INDEX IF NOT EXISTS ix_compliance_breaches_status
            ON compliance.compliance_breaches (status);

        CREATE INDEX IF NOT EXISTS ix_compliance_breaches_fund_id
            ON compliance.compliance_breaches (fund_id);

        CREATE TABLE IF NOT EXISTS compliance.compliance_actions (
            id UUID PRIMARY KEY,
            breach_id UUID NOT NULL REFERENCES compliance.compliance_breaches(id),
            action_type TEXT NOT NULL,
            comment TEXT NOT NULL,
            performed_by_user_id TEXT NOT NULL,
            performed_at TIMESTAMPTZ NOT NULL
        );

        CREATE INDEX IF NOT EXISTS ix_compliance_actions_breach_id
            ON compliance.compliance_actions (breach_id);
        """;

    public static async Task EnsureAsync(Func<NpgsqlConnection> connectionFactory, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory();
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(BootstrapSql, cancellationToken: cancellationToken));
    }
}
