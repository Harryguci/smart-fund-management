namespace AccountingService.Accounting;

/// <summary>
/// DDL for NAV run history stored in the shared fund_balance DB (survives reloads when accounting schema is absent).
/// </summary>
public static class NavCalculationRunsSchema
{
    public static readonly string Ensure = @"
CREATE SCHEMA IF NOT EXISTS fund_balance;
CREATE TABLE IF NOT EXISTS fund_balance.nav_calculation_runs (
  id UUID PRIMARY KEY,
  fund_id VARCHAR(80) NOT NULL,
  fund_aggregate_id UUID NULL,
  calculation_date TIMESTAMPTZ NOT NULL,
  status VARCHAR(32) NOT NULL DEFAULT 'Completed',
  total_assets NUMERIC(18,6) NOT NULL DEFAULT 0,
  total_liabilities NUMERIC(18,6) NOT NULL DEFAULT 0,
  outstanding_shares BIGINT NOT NULL DEFAULT 0,
  nav_per_share NUMERIC(18,6) NOT NULL DEFAULT 0,
  calculated_at_utc TIMESTAMPTZ NOT NULL,
  details_json TEXT NULL
);
CREATE INDEX IF NOT EXISTS ix_nav_calc_runs_time ON fund_balance.nav_calculation_runs (calculated_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_nav_calc_runs_fund_agg ON fund_balance.nav_calculation_runs (fund_aggregate_id);
";
}
