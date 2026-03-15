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

    public async Task InsertAsync(PaymentTransaction transaction)
    {
        const string sql = @"
            INSERT INTO ""PaymentTransactions"" (
                ""TransactionId"", ""InvestorId"", ""BankAccountId"", ""Type"", ""Amount"", ""Currency"",
                ""Status"", ""Method"", ""Provider"", ""IdempotencyKey"", ""InitiatedAt"", ""CompletedAt"",
                ""RetryCount"", ""ExternalTransactionId""
            ) VALUES (
                @TransactionId, @InvestorId, @BankAccountId, @Type, @Amount, @Currency,
                @Status, @Method, @Provider, @IdempotencyKey, @InitiatedAt, @CompletedAt,
                @RetryCount, @ExternalTransactionId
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
                ""ExternalTransactionId"" = @ExternalTransactionId
            WHERE ""TransactionId"" = @TransactionId;
        ";

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(sql, transaction);
    }
}
