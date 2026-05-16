using Dapper;
using Npgsql;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class PaymentCreditRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly ILogger<PaymentCreditRepository> _logger;

    public PaymentCreditRepository(Func<NpgsqlConnection> connectionFactory, ILogger<PaymentCreditRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task ApplyCreditAsync(PaymentConfirmedEvent evt, CancellationToken ct)
    {
        const string sql = """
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

            WITH inserted AS (
                INSERT INTO fund_balance.investor_wallet_credits (
                    transaction_id, investor_id, amount, currency, provider, method, occurred_at_utc
                ) VALUES (
                    @TransactionId, @InvestorId, @Amount, @Currency, @Provider, @Method, @OccurredAtUtc
                )
                ON CONFLICT (transaction_id) DO NOTHING
                RETURNING transaction_id
            ),
            upsert_balance AS (
                INSERT INTO fund_balance.investor_wallet_balances (investor_id, currency, balance, updated_at_utc)
                SELECT @InvestorId, @Currency, @Amount, NOW()
                FROM inserted
                ON CONFLICT (investor_id, currency)
                DO UPDATE SET
                    balance = fund_balance.investor_wallet_balances.balance + EXCLUDED.balance,
                    updated_at_utc = NOW()
                RETURNING investor_id
            )
            INSERT INTO fund_balance.fund_flows (
                fund_id, fund_name, type, amount, currency, investor_name, channel, created_at
            )
            SELECT
                'WALLET', 'Wallet Deposits', 'subscription', @Amount, @Currency, @InvestorId::text, @Channel, NOW()
            FROM upsert_balance;
            """;

        var channel = ResolveFundFlowChannel(evt);

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                evt.TransactionId,
                evt.InvestorId,
                evt.Amount,
                evt.Currency,
                Provider = evt.Provider.ToString(),
                Method = evt.Method.ToString(),
                evt.OccurredAtUtc,
                Channel = channel
            },
            cancellationToken: ct));

        _logger.LogInformation(
            "Applied wallet credit for transaction {TransactionId} investor {InvestorId} purpose {Purpose} fundId {FundId}",
            evt.TransactionId,
            evt.InvestorId,
            evt.Purpose,
            evt.FundId);
    }

    private static string ResolveFundFlowChannel(PaymentConfirmedEvent evt)
    {
        if (evt.Provider == PaymentProviderType.PayOS)
        {
            return string.Equals(evt.DepositFlow, "checkout", StringComparison.OrdinalIgnoreCase)
                ? "PayOS_Checkout"
                : "PayOS_VietQR";
        }

        if (evt.Provider == PaymentProviderType.ManualBankTransfer)
        {
            return "ManualDeposit";
        }

        return evt.Provider.ToString();
    }
}
