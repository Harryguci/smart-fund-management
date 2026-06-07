using Dapper;
using Npgsql;

namespace MarketDataService.Api.Infrastructure;

internal static class DatabaseInitializer
{
    public static async Task EnsureCreatedAsync(NpgsqlConnection connection, IEnumerable<string>? defaultSymbols, CancellationToken ct)
    {
        const string sql = """
            create schema if not exists market_data;

            create table if not exists market_data.market_symbols (
                symbol text primary key,
                is_active boolean not null default true,
                polling_tier text not null default 'default',
                provider_name text not null default '',
                created_at timestamptz not null default now()
            );

            create table if not exists market_data.market_quotes (
                id bigserial primary key,
                symbol text not null,
                ts_utc timestamptz not null,
                last_price numeric(18,6) not null,
                bid numeric(18,6) null,
                ask numeric(18,6) null,
                volume bigint null,
                currency text not null default 'USD',
                provider text not null default 'unknown',
                provider_ts_utc timestamptz null,
                sequence bigint null,
                ingested_at timestamptz not null default now(),
                ingest_id uuid not null
            );

            create index if not exists ix_market_quotes_symbol_ts on market_data.market_quotes(symbol, ts_utc desc);

            create table if not exists market_data.market_alert_rules (
                rule_id text primary key,
                symbol text not null,
                condition text not null, -- price_gt | price_lt
                threshold numeric(18,6) not null,
                cooldown_seconds int not null default 300,
                severity text not null default 'medium',
                is_active boolean not null default true,
                created_at timestamptz not null default now()
            );

            create index if not exists ix_market_alert_rules_symbol on market_data.market_alert_rules(symbol)
                where is_active = true;

            create table if not exists market_data.market_alert_events (
                id bigserial primary key,
                rule_id text not null,
                symbol text not null,
                condition text not null,
                threshold numeric(18,6) not null,
                trigger_price numeric(18,6) not null,
                severity text not null,
                triggered_at timestamptz not null,
                ingest_id uuid not null
            );

            create index if not exists ix_market_alert_events_rule_time on market_data.market_alert_events(rule_id, triggered_at desc);

            create table if not exists market_data.price_overrides (
                symbol text primary key,
                override_price numeric(18,6) not null,
                reason text null,
                created_by_sub text null,
                updated_at timestamptz not null default now()
            );

            create table if not exists market_data.eod_bars (
                id bigserial primary key,
                provider text not null default 'eoddata',
                exchange text not null,
                symbol text not null,
                bar_date date not null,
                open_price numeric(18,6) not null,
                high_price numeric(18,6) not null,
                low_price numeric(18,6) not null,
                close_price numeric(18,6) not null,
                volume bigint null,
                currency text null,
                source_ts_utc timestamptz null,
                ingested_at timestamptz not null default now(),
                unique (provider, exchange, symbol, bar_date)
            );

            create index if not exists ix_eod_bars_symbol_date on market_data.eod_bars(symbol, bar_date desc);
            create index if not exists ix_eod_bars_ex_sym on market_data.eod_bars(exchange, symbol, bar_date desc);

            create table if not exists market_data.scheduler_settings (
                id int primary key default 1,
                polling_interval_seconds int not null default 60,
                start_time_utc time not null default '00:00:00',
                end_time_utc time not null default '23:59:59',
                ignored_dates date[] null,
                ignored_days_of_week int[] null, -- 0=Sunday, 6=Saturday
                updated_at timestamptz not null default now(),
                constraint single_row check (id = 1)
            );

            insert into market_data.scheduler_settings (id)
            values (1)
            on conflict do nothing;

            -- Migration for existing tables
            alter table market_data.market_symbols add column if not exists provider_name text not null default '';
            alter table market_data.market_symbols add column if not exists polling_tier text not null default 'default';
            alter table market_data.market_quotes add column if not exists provider text not null default 'unknown';
            alter table market_data.market_quotes add column if not exists provider_ts_utc timestamptz null;
            alter table market_data.market_quotes add column if not exists sequence bigint null;

            update market_data.market_quotes
            set currency = 'VND'
            where provider = 'rest-json'
              and (currency is null or upper(currency) <> 'VND');
            """;


        await connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: ct));

        if (defaultSymbols != null && defaultSymbols.Any())
        {
            const string seedSql = """
                insert into market_data.market_symbols as ms (symbol, is_active, polling_tier, provider_name)
                values (@symbol, true, 'default', @providerName)
                on conflict (symbol)
                do update set provider_name = case
                    when ms.provider_name = '' then excluded.provider_name
                    else ms.provider_name
                end;
                """;

            foreach (var symbol in defaultSymbols)
            {
                var normalized = (symbol ?? string.Empty).Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(normalized)) continue;

                await connection.ExecuteAsync(new CommandDefinition(
                    seedSql,
                    new
                    {
                        symbol = normalized,
                        providerName = MarketSymbolRouting.ResolvePrimaryProvider(normalized),
                    },
                    cancellationToken: ct));
            }
        }
    }

}

