using System.Text;
using AuditService.Api;
using AuditService.Api.Contracts;
using Dapper;
using Npgsql;

namespace AuditService.Api.Infrastructure;

internal sealed class DapperAuditLogRepository : IAuditLogRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperAuditLogRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<AuditEntryDto>> QueryAsync(
        AuditStreamFiltersDto filters,
        CancellationToken cancellationToken)
    {
        var sql = new StringBuilder(
            """
            select
                id::text        as Id,
                timestamp       as Timestamp,
                user_id         as UserId,
                user_name       as UserName,
                action          as Action,
                entity_type     as EntityType,
                entity_id       as EntityId,
                entity_display  as EntityDisplay,
                details         as Details,
                result          as Result
            from audit_logs
            where 1 = 1
            """);

        var parameters = new DynamicParameters();

        if (filters.FromDate is not null)
        {
            sql.Append(" and timestamp >= @fromDate");
            parameters.Add("fromDate", filters.FromDate);
        }

        if (filters.ToDate is not null)
        {
            sql.Append(" and timestamp <= @toDate");
            parameters.Add("toDate", filters.ToDate);
        }

        if (!string.IsNullOrWhiteSpace(filters.Actor))
        {
            sql.Append(" and (user_id ilike @actorPattern or user_name ilike @actorPattern)");
            parameters.Add("actorPattern", $"%{filters.Actor}%");
        }

        if (!string.IsNullOrWhiteSpace(filters.UserId))
        {
            sql.Append(" and user_id = @userId");
            parameters.Add("userId", filters.UserId);
        }

        if (!string.IsNullOrWhiteSpace(filters.EntityId))
        {
            sql.Append(" and entity_id = @entityId");
            parameters.Add("entityId", filters.EntityId);
        }

        if (filters.EntityType is not null)
        {
            sql.Append(" and entity_type = @entityType");
            parameters.Add("entityType", filters.EntityType.ToString()?.ToLowerInvariant());
        }

        if (!string.IsNullOrWhiteSpace(filters.Action))
        {
            sql.Append(" and action ilike @actionPattern");
            parameters.Add("actionPattern", $"%{filters.Action}%");
        }

        if (!string.IsNullOrWhiteSpace(filters.Result))
        {
            sql.Append(" and result ilike @resultPattern");
            parameters.Add("resultPattern", $"%{filters.Result}%");
        }

        sql.Append(" order by timestamp desc, id desc");
        sql.Append(" limit @limit offset @offset");

        var limit = Math.Clamp(filters.Limit ?? AuditStreamQuery.DefaultLimit, 1, AuditStreamQuery.MaxLimit);
        var offset = Math.Max(filters.Offset ?? 0, 0);

        parameters.Add("limit", limit);
        parameters.Add("offset", offset);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<AuditEntryDto>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task CreateAsync(
        CreateAuditEntryRequestDto request,
        CancellationToken cancellationToken)
    {
        const string sql = """
            insert into audit_logs (
                id,
                timestamp,
                user_id,
                user_name,
                action,
                entity_type,
                entity_id,
                entity_display,
                details,
                result
            ) values (
                @id,
                @timestamp,
                @userId,
                @userName,
                @action,
                @entityType,
                @entityId,
                @entityDisplay,
                @details,
                @result
            )
            """;

        await using var connection = _connectionFactory();
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    id = Guid.NewGuid(),
                    timestamp = request.Timestamp ?? DateTimeOffset.UtcNow,
                    userId = request.UserId,
                    userName = request.UserName,
                    action = request.Action,
                    entityType = request.EntityType.ToString().ToLowerInvariant(),
                    entityId = request.EntityId,
                    entityDisplay = request.EntityDisplay,
                    details = request.Details,
                    result = request.Result
                },
                cancellationToken: cancellationToken));
    }
}

