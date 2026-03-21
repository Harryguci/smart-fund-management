using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using Npgsql;
using PaymentService.Api.Models;

namespace PaymentService.Api.Repositories;

public interface IPaymentTransactionRepository
{
    Task<PaymentTransaction?> GetByIdAsync(Guid transactionId);
    Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey);
    Task<PaymentTransaction?> GetByExternalTransactionIdAsync(string externalTransactionId);
    Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit);
    Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
        Guid investorId,
        Models.Enums.PaymentStatus? status,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize);
    Task InsertAsync(PaymentTransaction transaction);
    Task UpdateAsync(PaymentTransaction transaction);
}

public class PaymentTransactionRepository : IPaymentTransactionRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public PaymentTransactionRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<PaymentTransaction?> GetByIdAsync(Guid transactionId)
    {
        const string sql = @"
            SELECT * FROM ""PaymentTransactions""
            WHERE ""TransactionId"" = @TransactionId;
        ";

        await using var connection = _connectionFactory();
        return await connection.QuerySingleOrDefaultAsync<PaymentTransaction>(sql, new { TransactionId = transactionId });
    }

    public async Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey)
    {
        const string sql = @"
            SELECT * FROM ""PaymentTransactions""
            WHERE ""IdempotencyKey"" = @IdempotencyKey;
        ";

        await using var connection = _connectionFactory();
        return await connection.QueryFirstOrDefaultAsync<PaymentTransaction>(sql, new { IdempotencyKey = idempotencyKey });
    }

    public async Task<PaymentTransaction?> GetByExternalTransactionIdAsync(string externalTransactionId)
    {
        const string sql = @"
            SELECT * FROM ""PaymentTransactions""
            WHERE ""ExternalTransactionId"" = @ExternalTransactionId;
        ";

        await using var connection = _connectionFactory();
        return await connection.QueryFirstOrDefaultAsync<PaymentTransaction>(sql, new { ExternalTransactionId = externalTransactionId });
    }

    public async Task<IReadOnlyList<PaymentTransaction>> GetPendingManualDepositsAsync(int limit)
    {
        const string sql = @"
            SELECT * FROM ""PaymentTransactions""
            WHERE ""Type"" = @Type
              AND ""Provider"" = @Provider
              AND ""Status"" = @Status
            ORDER BY ""InitiatedAt"" ASC
            LIMIT @Limit;
        ";

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<PaymentTransaction>(sql, new
        {
            Type = Models.Enums.TransactionType.Deposit,
            Provider = Models.Enums.PaymentProviderType.ManualBankTransfer,
            Status = Models.Enums.PaymentStatus.Pending,
            Limit = Math.Max(1, limit)
        });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<PaymentTransaction>> GetInvestorDepositsAsync(
        Guid investorId,
        Models.Enums.PaymentStatus? status,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize)
    {
        const string sql = @"
            SELECT * FROM ""PaymentTransactions""
            WHERE ""InvestorId"" = @InvestorId
              AND ""Type"" = @Type
              AND (@Status::text IS NULL OR ""Status"" = @Status)
              AND (@FromUtc::timestamptz IS NULL OR ""InitiatedAt"" >= @FromUtc)
              AND (@ToUtc::timestamptz IS NULL OR ""InitiatedAt"" <= @ToUtc)
            ORDER BY ""InitiatedAt"" DESC
            OFFSET @Offset
            LIMIT @Limit;
        ";

        var normalizedPage = Math.Max(1, page);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (normalizedPage - 1) * normalizedPageSize;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<PaymentTransaction>(sql, new
        {
            InvestorId = investorId,
            Type = Models.Enums.TransactionType.Deposit,
            Status = status,
            FromUtc = fromUtc,
            ToUtc = toUtc,
            Offset = offset,
            Limit = normalizedPageSize
        });
        return rows.AsList();
    }

    public async Task InsertAsync(PaymentTransaction transaction)
    {
        const string sql = @"
            INSERT INTO ""PaymentTransactions"" (
                ""TransactionId"", ""InvestorId"", ""BankAccountId"", ""Type"", ""Amount"", ""Currency"",
                ""Status"", ""Method"", ""Provider"", ""IdempotencyKey"", ""InitiatedAt"", ""CompletedAt"",
                ""RetryCount"", ""ExternalTransactionId"", ""ReviewedBy"", ""ReviewedAt"", ""ReviewNote"", ""EvidenceReference""
            ) VALUES (
                @TransactionId, @InvestorId, @BankAccountId, @Type, @Amount, @Currency,
                @Status, @Method, @Provider, @IdempotencyKey, @InitiatedAt, @CompletedAt,
                @RetryCount, @ExternalTransactionId, @ReviewedBy, @ReviewedAt, @ReviewNote, @EvidenceReference
            );
        ";

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(sql, transaction);
    }

    public async Task UpdateAsync(PaymentTransaction transaction)
    {
        const string sql = @"
            UPDATE ""PaymentTransactions"" SET
                ""Status"" = @Status,
                ""CompletedAt"" = @CompletedAt,
                ""RetryCount"" = @RetryCount,
                ""ExternalTransactionId"" = @ExternalTransactionId,
                ""ReviewedBy"" = @ReviewedBy,
                ""ReviewedAt"" = @ReviewedAt,
                ""ReviewNote"" = @ReviewNote,
                ""EvidenceReference"" = @EvidenceReference
            WHERE ""TransactionId"" = @TransactionId;
        ";

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(sql, transaction);
    }
}
