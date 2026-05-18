using Dapper;
using Npgsql;

namespace TradingService.Api.Infrastructure;

internal static class DatabaseInitializer
{
    public static async Task EnsureCreatedAsync(NpgsqlConnection connection, CancellationToken ct)
    {
        const string sql = """
            create extension if not exists pgcrypto;

            create schema if not exists trading;

            create table if not exists trading.portfolios (
                portfolio_id uuid primary key default gen_random_uuid(),
                fund_id varchar(50) not null,
                name varchar(255) not null,
                base_currency varchar(10) not null default 'USD',
                status varchar(50) not null default 'Active',
                created_at timestamptz not null default now(),
                updated_at timestamptz not null default now()
            );

            create index if not exists ix_portfolios_fund_id on trading.portfolios(fund_id);

            create table if not exists trading.orders (
                order_id uuid primary key default gen_random_uuid(),
                portfolio_id uuid not null references trading.portfolios(portfolio_id) on delete restrict,
                side varchar(10) not null,
                symbol text not null,
                order_type varchar(20) not null,
                quantity numeric(18,6) not null,
                limit_price numeric(18,6) null,
                status varchar(30) not null,
                notes text null,

                created_by text not null,
                created_at timestamptz not null default now(),

                submitted_by text null,
                submitted_at timestamptz null,

                approved_by text null,
                approved_at timestamptz null,

                cancelled_by text null,
                cancelled_at timestamptz null,
                cancel_reason text null,

                executed_quantity numeric(18,6) not null default 0,
                executed_notional numeric(19,6) not null default 0,

                updated_at timestamptz not null default now(),

                constraint ck_orders_side check (side in ('Buy','Sell')),
                constraint ck_orders_type check (order_type in ('Market','Limit')),
                constraint ck_orders_status check (status in ('Draft','Submitted','Approved','Rejected','PartiallyExecuted','Completed','Cancelled')),
                constraint ck_orders_qty check (quantity > 0),
                constraint ck_orders_limit_price check (order_type <> 'Limit' or limit_price is not null)
            );

            create index if not exists ix_orders_portfolio_status on trading.orders(portfolio_id, status);
            create index if not exists ix_orders_symbol_created_at on trading.orders(symbol, created_at desc);
            create index if not exists ix_orders_created_at on trading.orders(created_at desc);

            create table if not exists trading.order_status_history (
                id bigserial primary key,
                order_id uuid not null references trading.orders(order_id) on delete cascade,
                from_status varchar(30) null,
                to_status varchar(30) not null,
                changed_by text not null,
                changed_at timestamptz not null default now(),
                note text null
            );

            create index if not exists ix_order_status_history_order_time on trading.order_status_history(order_id, changed_at desc);

            create table if not exists trading.executions (
                execution_id uuid primary key default gen_random_uuid(),
                order_id uuid not null references trading.orders(order_id) on delete cascade,
                executed_qty numeric(18,6) not null,
                executed_price numeric(18,6) not null,
                executed_at timestamptz not null,
                venue text null,
                recorded_by text not null,
                created_at timestamptz not null default now(),

                constraint ck_executions_qty check (executed_qty > 0),
                constraint ck_executions_price check (executed_price > 0)
            );

            create index if not exists ix_executions_order_time on trading.executions(order_id, executed_at desc);

            create table if not exists trading.positions (
                portfolio_id uuid not null references trading.portfolios(portfolio_id) on delete cascade,
                symbol text not null,
                quantity numeric(18,6) not null,
                avg_cost numeric(18,6) not null,
                updated_at timestamptz not null default now(),
                primary key (portfolio_id, symbol)
            );

            create index if not exists ix_positions_portfolio on trading.positions(portfolio_id);

            create table if not exists trading.cash_ledger (
                portfolio_id uuid not null references trading.portfolios(portfolio_id) on delete cascade,
                currency varchar(10) not null,
                balance numeric(19,4) not null default 0,
                updated_at timestamptz not null default now(),
                primary key (portfolio_id, currency)
            );

            create table if not exists trading.portfolio_money_flows (
                entry_id uuid primary key default gen_random_uuid(),
                portfolio_id uuid not null references trading.portfolios(portfolio_id) on delete cascade,
                fund_id varchar(50) not null,
                entry_type varchar(40) not null,
                direction varchar(10) not null,
                amount numeric(19,4) not null,
                currency varchar(10) not null,
                occurred_at timestamptz not null,
                source varchar(255),
                reason varchar(255),
                notes text,
                source_order_id uuid null references trading.orders(order_id) on delete set null,
                source_execution_id uuid null references trading.executions(execution_id) on delete set null,
                is_system_generated boolean not null default false,
                created_by varchar(255) not null,
                created_at timestamptz not null default now(),
                constraint ck_portfolio_money_flows_amount_positive check (amount > 0),
                constraint ck_portfolio_money_flows_direction check (direction in ('In', 'Out'))
            );

            create index if not exists ix_portfolio_money_flows_portfolio_time
                on trading.portfolio_money_flows(portfolio_id, occurred_at desc);

            create unique index if not exists ux_portfolio_money_flows_source_execution
                on trading.portfolio_money_flows(source_execution_id)
                where source_execution_id is not null;

            create index if not exists ix_portfolio_money_flows_source_order_id
                on trading.portfolio_money_flows(source_order_id);
            """;

        await connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: ct));
    }
}

