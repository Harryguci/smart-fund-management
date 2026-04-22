using System.Text;
using Dapper;
using Npgsql;
using TradingService.Api.Contracts;
using TradingService.Api.Infrastructure;

namespace TradingService.Api.Repositories;

internal sealed class CertificateRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public CertificateRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<CertificateTypeDto> CreateCertificateTypeAsync(CreateCertificateTypeRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.fund_certificate_types (
                fund_id, certificate_code, certificate_name, currency, unit_nav
            )
            values (
                @fundId, @certificateCode, @certificateName, @currency, @unitNav
            )
            returning
                type_id as TypeId,
                fund_id as FundId,
                certificate_code as CertificateCode,
                certificate_name as CertificateName,
                currency as Currency,
                unit_nav as UnitNav,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<CertificateTypeDto>(
            new CommandDefinition(sql, new
            {
                request.FundId,
                request.CertificateCode,
                request.CertificateName,
                request.Currency,
                request.UnitNav
            }, cancellationToken: ct));

        return created;
    }

    public async Task<CertificateTypeDto?> GetCertificateTypeAsync(Guid typeId, CancellationToken ct)
    {
        const string sql = """
            select
                type_id as TypeId,
                fund_id as FundId,
                certificate_code as CertificateCode,
                certificate_name as CertificateName,
                currency as Currency,
                unit_nav as UnitNav,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.fund_certificate_types
            where type_id = @typeId;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateTypeDto>(
            new CommandDefinition(sql, new { typeId }, cancellationToken: ct));
        return result;
    }

    public async Task<CertificateTypeDto?> UpdateCertificateTypeAsync(Guid typeId, UpdateCertificateTypeRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("typeId", typeId);

        if (request.CertificateName is not null)
        {
            updates.Add("certificate_name = @certificateName");
            parameters.Add("certificateName", request.CertificateName);
        }

        if (request.Currency is not null)
        {
            updates.Add("currency = @currency");
            parameters.Add("currency", request.Currency);
        }

        if (request.UnitNav.HasValue)
        {
            updates.Add("unit_nav = @unitNav");
            parameters.Add("unitNav", request.UnitNav.Value);
        }

        if (request.IsActive.HasValue)
        {
            updates.Add("is_active = @isActive");
            parameters.Add("isActive", request.IsActive.Value);
        }

        if (updates.Count == 0)
        {
            return await GetCertificateTypeAsync(typeId, ct);
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.fund_certificate_types
            set {string.Join(", ", updates)}
            where type_id = @typeId
            returning
                type_id as TypeId,
                fund_id as FundId,
                certificate_code as CertificateCode,
                certificate_name as CertificateName,
                currency as Currency,
                unit_nav as UnitNav,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateTypeDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));
        return result;
    }

    public async Task<IReadOnlyList<CertificateTypeDto>> GetCertificateTypesAsync(CertificateTypeQuery query, CancellationToken ct)
    {
        var sqlBuilder = new StringBuilder("""
            select
                type_id as TypeId,
                fund_id as FundId,
                certificate_code as CertificateCode,
                certificate_name as CertificateName,
                currency as Currency,
                unit_nav as UnitNav,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.fund_certificate_types
            where 1=1
            """);

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.FundId))
        {
            sqlBuilder.Append(" and fund_id = @fundId");
            parameters.Add("fundId", query.FundId);
        }

        if (query.IsActive.HasValue)
        {
            sqlBuilder.Append(" and is_active = @isActive");
            parameters.Add("isActive", query.IsActive.Value);
        }

        sqlBuilder.Append(" order by certificate_code");
        sqlBuilder.Append(" limit @pageSize offset @offset");

        parameters.Add("pageSize", query.PageSize);
        parameters.Add("offset", (query.Page - 1) * query.PageSize);

        await using var conn = _connectionFactory();
        var results = await conn.QueryAsync<CertificateTypeDto>(
            new CommandDefinition(sqlBuilder.ToString(), parameters, cancellationToken: ct));
        return results.ToList();
    }

    public async Task<CertificateBalanceDto?> GetCertificateBalanceAsync(Guid portfolioId, Guid certificateTypeId, CancellationToken ct)
    {
        const string sql = """
            select
                b.balance_id as BalanceId,
                b.portfolio_id as PortfolioId,
                b.certificate_type_id as CertificateTypeId,
                t.certificate_code as CertificateCode,
                t.certificate_name as CertificateName,
                b.quantity as Quantity,
                b.available_quantity as AvailableQuantity,
                b.pending_in_quantity as PendingInQuantity,
                b.pending_out_quantity as PendingOutQuantity,
                b.last_valuation_price as LastValuationPrice,
                b.last_valuation_date as LastValuationDate,
                b.updated_at as UpdatedAt
            from trading.fund_certificate_balances b
            inner join trading.fund_certificate_types t on b.certificate_type_id = t.type_id
            where b.portfolio_id = @portfolioId and b.certificate_type_id = @certificateTypeId;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateBalanceDto>(
            new CommandDefinition(sql, new { portfolioId, certificateTypeId }, cancellationToken: ct));
        return result;
    }

    public async Task<IReadOnlyList<CertificateBalanceDto>> GetCertificateBalancesByPortfolioAsync(Guid portfolioId, CancellationToken ct)
    {
        const string sql = """
            select
                b.balance_id as BalanceId,
                b.portfolio_id as PortfolioId,
                b.certificate_type_id as CertificateTypeId,
                t.certificate_code as CertificateCode,
                t.certificate_name as CertificateName,
                b.quantity as Quantity,
                b.available_quantity as AvailableQuantity,
                b.pending_in_quantity as PendingInQuantity,
                b.pending_out_quantity as PendingOutQuantity,
                b.last_valuation_price as LastValuationPrice,
                b.last_valuation_date as LastValuationDate,
                b.updated_at as UpdatedAt
            from trading.fund_certificate_balances b
            inner join trading.fund_certificate_types t on b.certificate_type_id = t.type_id
            where b.portfolio_id = @portfolioId
            order by t.certificate_code;
            """;

        await using var conn = _connectionFactory();
        var results = await conn.QueryAsync<CertificateBalanceDto>(
            new CommandDefinition(sql, new { portfolioId }, cancellationToken: ct));
        return results.ToList();
    }

    public async Task<CertificateBalanceDto?> AdjustCertificateBalanceAsync(
        Guid portfolioId, Guid certificateTypeId, AdjustCertificateBalanceRequest request, string actor, CancellationToken ct)
    {
        const string sql = """
            with updated as (
                update trading.fund_certificate_balances
                set
                    quantity = quantity + @quantityDelta,
                    available_quantity = available_quantity + @quantityDelta,
                    updated_at = now()
                where portfolio_id = @portfolioId and certificate_type_id = @certificateTypeId
                returning
                    balance_id as BalanceId,
                    portfolio_id as PortfolioId,
                    certificate_type_id as CertificateTypeId,
                    quantity as Quantity,
                    available_quantity as AvailableQuantity,
                    pending_in_quantity as PendingInQuantity,
                    pending_out_quantity as PendingOutQuantity,
                    last_valuation_price as LastValuationPrice,
                    last_valuation_date as LastValuationDate,
                    updated_at as UpdatedAt
            )
            select
                u.BalanceId,
                u.PortfolioId,
                u.CertificateTypeId,
                t.certificate_code as CertificateCode,
                t.certificate_name as CertificateName,
                u.Quantity,
                u.AvailableQuantity,
                u.PendingInQuantity,
                u.PendingOutQuantity,
                u.LastValuationPrice,
                u.LastValuationDate,
                u.UpdatedAt
            from updated u
            inner join trading.fund_certificate_types t on u.certificate_type_id = t.type_id;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateBalanceDto>(
            new CommandDefinition(sql, new
            {
                portfolioId,
                certificateTypeId,
                quantityDelta = request.QuantityDelta
            }, cancellationToken: ct));

        return result;
    }

    public async Task<CertificateTransferDto> CreateCertificateTransferAsync(CreateCertificateTransferRequest request, string actor, CancellationToken ct)
    {
        var totalAmount = request.UnitPrice.HasValue ? request.UnitPrice.Value * request.Quantity : (decimal?)null;

        const string sql = """
            insert into trading.fund_certificate_transfers (
                transfer_type, certificate_type_id, source_portfolio_id, target_portfolio_id,
                quantity, unit_price, total_amount, currency, status, transfer_date,
                reference_number, notes, created_by
            )
            values (
                @transferType::text, @certificateTypeId, @sourcePortfolioId, @targetPortfolioId,
                @quantity, @unitPrice, @totalAmount, coalesce(@currency, 'USD'), 'DRAFT', @transferDate,
                @referenceNumber, @notes, @createdBy
            )
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new
            {
                transferType = request.TransferType.ToString(),
                request.CertificateTypeId,
                request.SourcePortfolioId,
                request.TargetPortfolioId,
                request.Quantity,
                request.UnitPrice,
                totalAmount,
                currency = "USD", // Default
                request.TransferDate,
                request.ReferenceNumber,
                request.Notes,
                createdBy = actor
            }, cancellationToken: ct));

        // Add initial status history
        await AddCertificateTransferHistoryAsync(created.TransferId, null, "DRAFT", actor, "Transfer created", ct);

        // TODO: Populate certificate code/name and portfolio names
        return created;
    }

    public async Task<CertificateTransferDto?> GetCertificateTransferAsync(Guid transferId, CancellationToken ct)
    {
        const string sql = """
            select
                t.transfer_id as TransferId,
                t.transfer_type as TransferType,
                t.certificate_type_id as CertificateTypeId,
                ct.certificate_code as CertificateCode,
                ct.certificate_name as CertificateName,
                t.source_portfolio_id as SourcePortfolioId,
                sp.name as SourcePortfolioName,
                t.target_portfolio_id as TargetPortfolioId,
                tp.name as TargetPortfolioName,
                t.quantity as Quantity,
                t.unit_price as UnitPrice,
                t.total_amount as TotalAmount,
                t.currency as Currency,
                t.status as Status,
                t.transfer_date as TransferDate,
                t.settlement_date as SettlementDate,
                t.reference_number as ReferenceNumber,
                t.notes as Notes,
                t.created_by as CreatedBy,
                t.created_at as CreatedAt,
                t.submitted_by as SubmittedBy,
                t.submitted_at as SubmittedAt,
                t.approved_by as ApprovedBy,
                t.approved_at as ApprovedAt,
                t.settled_by as SettledBy,
                t.settled_at as SettledAt,
                t.cancelled_by as CancelledBy,
                t.cancelled_at as CancelledAt,
                t.cancel_reason as CancelReason,
                t.updated_at as UpdatedAt
            from trading.fund_certificate_transfers t
            left join trading.fund_certificate_types ct on t.certificate_type_id = ct.type_id
            left join trading.portfolios sp on t.source_portfolio_id = sp.portfolio_id
            left join trading.portfolios tp on t.target_portfolio_id = tp.portfolio_id
            where t.transfer_id = @transferId;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new { transferId }, cancellationToken: ct));
        return result;
    }

    public async Task<CertificateTransferDto?> UpdateCertificateTransferAsync(Guid transferId, UpdateCertificateTransferRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("transferId", transferId);

        if (request.Quantity.HasValue)
        {
            updates.Add("quantity = @quantity");
            parameters.Add("quantity", request.Quantity.Value);
        }

        if (request.UnitPrice.HasValue)
        {
            updates.Add("unit_price = @unitPrice");
            parameters.Add("unitPrice", request.UnitPrice.Value);
            updates.Add("total_amount = quantity * @unitPrice");
        }

        if (request.TransferDate.HasValue)
        {
            updates.Add("transfer_date = @transferDate");
            parameters.Add("transferDate", request.TransferDate.Value);
        }

        if (request.ReferenceNumber is not null)
        {
            updates.Add("reference_number = @referenceNumber");
            parameters.Add("referenceNumber", request.ReferenceNumber);
        }

        if (request.Notes is not null)
        {
            updates.Add("notes = @notes");
            parameters.Add("notes", request.Notes);
        }

        if (updates.Count == 0)
        {
            return await GetCertificateTransferAsync(transferId, ct);
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.fund_certificate_transfers
            set {string.Join(", ", updates)}
            where transfer_id = @transferId and status = 'DRAFT'
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        if (result is not null)
        {
            // TODO: Populate certificate code/name and portfolio names
        }

        return result;
    }

    public async Task<CertificateTransferDto?> SubmitCertificateTransferAsync(Guid transferId, string actor, SubmitTransferRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();

        // Check if transfer exists and is in DRAFT status
        var existing = await GetCertificateTransferAsync(transferId, ct);
        if (existing == null || existing.Status != FundCertificateTransferStatus.Draft)
        {
            return null;
        }

        const string sql = """
            update trading.fund_certificate_transfers
            set
                status = 'SUBMITTED',
                submitted_by = @actor,
                submitted_at = now(),
                updated_at = now()
            where transfer_id = @transferId and status = 'DRAFT'
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new { transferId, actor }, cancellationToken: ct));

        if (result is not null)
        {
            await AddCertificateTransferHistoryAsync(transferId, "DRAFT", "SUBMITTED", actor, request.Notes ?? "Transfer submitted", ct);

            // TODO: Populate certificate code/name and portfolio names
        }

        return result;
    }

    public async Task<CertificateTransferDto?> ApproveCertificateTransferAsync(Guid transferId, string actor, ApproveTransferRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();

        // Check if transfer exists and is in SUBMITTED status
        var existing = await GetCertificateTransferAsync(transferId, ct);
        if (existing == null || existing.Status != FundCertificateTransferStatus.Submitted)
        {
            return null;
        }

        const string sql = """
            update trading.fund_certificate_transfers
            set
                status = 'APPROVED',
                approved_by = @actor,
                approved_at = now(),
                updated_at = now()
            where transfer_id = @transferId and status = 'SUBMITTED'
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new { transferId, actor }, cancellationToken: ct));

        if (result is not null)
        {
            await AddCertificateTransferHistoryAsync(transferId, "SUBMITTED", "APPROVED", actor, request.Notes ?? "Transfer approved", ct);

            // TODO: Populate certificate code/name and portfolio names
        }

        return result;
    }

    public async Task<CertificateTransferDto?> RejectCertificateTransferAsync(Guid transferId, string actor, RejectTransferRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();

        // Check if transfer exists and is in SUBMITTED status
        var existing = await GetCertificateTransferAsync(transferId, ct);
        if (existing == null || existing.Status != FundCertificateTransferStatus.Submitted)
        {
            return null;
        }

        const string sql = """
            update trading.fund_certificate_transfers
            set
                status = 'REJECTED',
                cancelled_by = @actor,
                cancelled_at = now(),
                cancel_reason = @reason,
                updated_at = now()
            where transfer_id = @transferId and status = 'SUBMITTED'
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new { transferId, actor, reason = request.Reason }, cancellationToken: ct));

        if (result is not null)
        {
            await AddCertificateTransferHistoryAsync(transferId, "SUBMITTED", "REJECTED", actor, $"Transfer rejected: {request.Reason}", ct);

            // TODO: Populate certificate code/name and portfolio names
        }

        return result;
    }

    public async Task<CertificateTransferDto?> SettleCertificateTransferAsync(Guid transferId, string actor, SettleTransferRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();

        // Check if transfer exists and is in APPROVED status
        var existing = await GetCertificateTransferAsync(transferId, ct);
        if (existing == null || existing.Status != FundCertificateTransferStatus.Approved)
        {
            return null;
        }

        // Begin transaction
        using var transaction = await conn.BeginTransactionAsync(ct);

        try
        {
            // Update transfer status
            const string updateSql = """
                update trading.fund_certificate_transfers
                set
                    status = 'SETTLED',
                    settled_by = @actor,
                    settled_at = now(),
                    settlement_date = @settlementDate,
                    updated_at = now()
                where transfer_id = @transferId and status = 'APPROVED'
                returning
                    transfer_id as TransferId,
                    transfer_type as TransferType,
                    certificate_type_id as CertificateTypeId,
                    source_portfolio_id as SourcePortfolioId,
                    target_portfolio_id as TargetPortfolioId,
                    quantity as Quantity,
                    unit_price as UnitPrice,
                    total_amount as TotalAmount,
                    currency as Currency,
                    status as Status,
                    transfer_date as TransferDate,
                    settlement_date as SettlementDate,
                    reference_number as ReferenceNumber,
                    notes as Notes,
                    created_by as CreatedBy,
                    created_at as CreatedAt,
                    submitted_by as SubmittedBy,
                    submitted_at as SubmittedAt,
                    approved_by as ApprovedBy,
                    approved_at as ApprovedAt,
                    settled_by as SettledBy,
                    settled_at as SettledAt,
                    cancelled_by as CancelledBy,
                    cancelled_at as CancelledAt,
                    cancel_reason as CancelReason,
                    updated_at as UpdatedAt;
                """;

            var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
                new CommandDefinition(updateSql, new
                {
                    transferId,
                    actor,
                    request.SettlementDate
                }, transaction, cancellationToken: ct));

            if (result == null)
            {
                await transaction.RollbackAsync(ct);
                return null;
            }

            // Update certificate balances based on transfer type
            string balanceUpdateSql = result.TransferType switch
            {
                FundCertificateTransferType.Issuance => """
                    update trading.fund_certificate_balances
                    set
                        quantity = quantity + @quantity,
                        available_quantity = available_quantity + @quantity,
                        updated_at = now()
                    where portfolio_id = @targetPortfolioId and certificate_type_id = @certificateTypeId;
                    """,
                FundCertificateTransferType.Redemption => """
                    update trading.fund_certificate_balances
                    set
                        quantity = quantity - @quantity,
                        available_quantity = available_quantity - @quantity,
                        pending_out_quantity = pending_out_quantity - @quantity,
                        updated_at = now()
                    where portfolio_id = @sourcePortfolioId and certificate_type_id = @certificateTypeId;
                    """,
                FundCertificateTransferType.InternalTransfer => """
                    update trading.fund_certificate_balances
                    set
                        quantity = quantity - @quantity,
                        available_quantity = available_quantity - @quantity,
                        pending_out_quantity = pending_out_quantity - @quantity,
                        updated_at = now()
                    where portfolio_id = @sourcePortfolioId and certificate_type_id = @certificateTypeId;
                    
                    update trading.fund_certificate_balances
                    set
                        quantity = quantity + @quantity,
                        available_quantity = available_quantity + @quantity,
                        pending_in_quantity = pending_in_quantity - @quantity,
                        updated_at = now()
                    where portfolio_id = @targetPortfolioId and certificate_type_id = @certificateTypeId;
                    """,
                _ => throw new InvalidOperationException($"Unsupported transfer type: {result.TransferType}")
            };

            await conn.ExecuteAsync(
                new CommandDefinition(balanceUpdateSql, new
                {
                    quantity = result.Quantity,
                    sourcePortfolioId = result.SourcePortfolioId,
                    targetPortfolioId = result.TargetPortfolioId,
                    certificateTypeId = result.CertificateTypeId
                }, transaction, cancellationToken: ct));

            await AddCertificateTransferHistoryAsync(transferId, "APPROVED", "SETTLED", actor, request.Notes ?? "Transfer settled", ct, conn, transaction);

            await transaction.CommitAsync(ct);

            // TODO: Populate certificate code/name and portfolio names
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<CertificateTransferDto?> CancelCertificateTransferAsync(Guid transferId, string actor, CancelTransferRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();

        // Check if transfer exists and is in DRAFT or SUBMITTED status
        var existing = await GetCertificateTransferAsync(transferId, ct);
        if (existing == null || (existing.Status != FundCertificateTransferStatus.Draft && existing.Status != FundCertificateTransferStatus.Submitted))
        {
            return null;
        }

        const string sql = """
            update trading.fund_certificate_transfers
            set
                status = 'CANCELLED',
                cancelled_by = @actor,
                cancelled_at = now(),
                cancel_reason = @reason,
                updated_at = now()
            where transfer_id = @transferId and status in ('DRAFT', 'SUBMITTED')
            returning
                transfer_id as TransferId,
                transfer_type as TransferType,
                certificate_type_id as CertificateTypeId,
                source_portfolio_id as SourcePortfolioId,
                target_portfolio_id as TargetPortfolioId,
                quantity as Quantity,
                unit_price as UnitPrice,
                total_amount as TotalAmount,
                currency as Currency,
                status as Status,
                transfer_date as TransferDate,
                settlement_date as SettlementDate,
                reference_number as ReferenceNumber,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                settled_by as SettledBy,
                settled_at as SettledAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        var result = await conn.QuerySingleOrDefaultAsync<CertificateTransferDto>(
            new CommandDefinition(sql, new { transferId, actor, reason = request.Reason }, cancellationToken: ct));

        if (result is not null)
        {
            await AddCertificateTransferHistoryAsync(transferId, existing.Status.ToString(), "CANCELLED", actor, $"Transfer cancelled: {request.Reason}", ct);

            // TODO: Populate certificate code/name and portfolio names
        }

        return result;
    }

    public async Task<IReadOnlyList<CertificateTransferDto>> GetCertificateTransfersAsync(CertificateTransferQuery query, CancellationToken ct)
    {
        var sqlBuilder = new StringBuilder("""
            select
                t.transfer_id as TransferId,
                t.transfer_type as TransferType,
                t.certificate_type_id as CertificateTypeId,
                ct.certificate_code as CertificateCode,
                ct.certificate_name as CertificateName,
                t.source_portfolio_id as SourcePortfolioId,
                sp.name as SourcePortfolioName,
                t.target_portfolio_id as TargetPortfolioId,
                tp.name as TargetPortfolioName,
                t.quantity as Quantity,
                t.unit_price as UnitPrice,
                t.total_amount as TotalAmount,
                t.currency as Currency,
                t.status as Status,
                t.transfer_date as TransferDate,
                t.settlement_date as SettlementDate,
                t.reference_number as ReferenceNumber,
                t.notes as Notes,
                t.created_by as CreatedBy,
                t.created_at as CreatedAt,
                t.submitted_by as SubmittedBy,
                t.submitted_at as SubmittedAt,
                t.approved_by as ApprovedBy,
                t.approved_at as ApprovedAt,
                t.settled_by as SettledBy,
                t.settled_at as SettledAt,
                t.cancelled_by as CancelledBy,
                t.cancelled_at as CancelledAt,
                t.cancel_reason as CancelReason,
                t.updated_at as UpdatedAt
            from trading.fund_certificate_transfers t
            left join trading.fund_certificate_types ct on t.certificate_type_id = ct.type_id
            left join trading.portfolios sp on t.source_portfolio_id = sp.portfolio_id
            left join trading.portfolios tp on t.target_portfolio_id = tp.portfolio_id
            where 1=1
            """);

        var parameters = new DynamicParameters();

        if (query.TransferType.HasValue)
        {
            sqlBuilder.Append(" and t.transfer_type = @transferType");
            parameters.Add("transferType", query.TransferType.Value.ToString());
        }

        if (query.CertificateTypeId.HasValue)
        {
            sqlBuilder.Append(" and t.certificate_type_id = @certificateTypeId");
            parameters.Add("certificateTypeId", query.CertificateTypeId.Value);
        }

        if (query.PortfolioId.HasValue)
        {
            sqlBuilder.Append(" and (t.source_portfolio_id = @portfolioId or t.target_portfolio_id = @portfolioId)");
            parameters.Add("portfolioId", query.PortfolioId.Value);
        }

        if (query.Status.HasValue)
        {
            sqlBuilder.Append(" and t.status = @status");
            parameters.Add("status", query.Status.Value.ToString());
        }

        if (query.FromDate.HasValue)
        {
            sqlBuilder.Append(" and t.transfer_date >= @fromDate");
            parameters.Add("fromDate", query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            sqlBuilder.Append(" and t.transfer_date <= @toDate");
            parameters.Add("toDate", query.ToDate.Value);
        }

        sqlBuilder.Append(" order by t.created_at desc");
        sqlBuilder.Append(" limit @pageSize offset @offset");

        parameters.Add("pageSize", query.PageSize);
        parameters.Add("offset", (query.Page - 1) * query.PageSize);

        await using var conn = _connectionFactory();
        var results = await conn.QueryAsync<CertificateTransferDto>(
            new CommandDefinition(sqlBuilder.ToString(), parameters, cancellationToken: ct));
        return results.ToList();
    }

    public async Task<IReadOnlyList<TransferStatusHistoryDto>> GetCertificateTransferHistoryAsync(Guid transferId, CancellationToken ct)
    {
        const string sql = """
            select
                history_id as HistoryId,
                transfer_id as TransferId,
                from_status as FromStatus,
                to_status as ToStatus,
                changed_by as ChangedBy,
                changed_at as ChangedAt,
                note as Note,
                metadata as Metadata
            from trading.fund_certificate_transfer_history
            where transfer_id = @transferId
            order by changed_at desc;
            """;

        await using var conn = _connectionFactory();
        var results = await conn.QueryAsync<TransferStatusHistoryDto>(
            new CommandDefinition(sql, new { transferId }, cancellationToken: ct));
        return results.ToList();
    }

    private async Task AddCertificateTransferHistoryAsync(
        Guid transferId, string? fromStatus, string toStatus, string changedBy, string? note, CancellationToken ct,
        NpgsqlConnection? existingConnection = null, NpgsqlTransaction? transaction = null)
    {
        const string sql = """
            insert into trading.fund_certificate_transfer_history (
                transfer_id, from_status, to_status, changed_by, note
            )
            values (
                @transferId, @fromStatus, @toStatus, @changedBy, @note
            );
            """;

        if (existingConnection != null)
        {
            await existingConnection.ExecuteAsync(
                new CommandDefinition(sql, new
                {
                    transferId,
                    fromStatus,
                    toStatus,
                    changedBy,
                    note
                }, transaction, cancellationToken: ct));
        }
        else
        {
            await using var conn = _connectionFactory();
            await conn.ExecuteAsync(
                new CommandDefinition(sql, new
                {
                    transferId,
                    fromStatus,
                    toStatus,
                    changedBy,
                    note
                }, cancellationToken: ct));
        }
    }
}