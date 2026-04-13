using Dapper;
using Npgsql;

namespace NotificationService.Api.Infrastructure;

public sealed class DapperNotificationRepository : INotificationRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperNotificationRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task UpsertAsync(NotificationCreateModel model, CancellationToken ct)
    {
        const string sql = """
            insert into notifications (
                id, recipient_type, recipient_key, title, body, category, severity,
                source_event, source_correlation_id, created_at, read_at
            )
            values (
                @Id, @RecipientType, @RecipientKey, @Title, @Body, @Category, @Severity,
                @SourceEvent, @SourceCorrelationId, @CreatedAt, null
            )
            on conflict (source_event, source_correlation_id, recipient_type, recipient_key)
            do nothing;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);

        await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                Id = Guid.NewGuid(),
                model.RecipientType,
                model.RecipientKey,
                model.Title,
                model.Body,
                model.Category,
                model.Severity,
                model.SourceEvent,
                model.SourceCorrelationId,
                model.CreatedAt
            },
            cancellationToken: ct));
    }

    public async Task<IReadOnlyList<NotificationReadModel>> GetForUserAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        bool unreadOnly,
        int limit,
        int offset,
        CancellationToken ct)
    {
        var roleKeys = roles.Select(r => r.Trim().ToLowerInvariant()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToArray();
        var userKey = userId.ToString();

        var sql = """
            select id, recipient_type as RecipientType, recipient_key as RecipientKey, title, body, category,
                   severity, source_event as SourceEvent, source_correlation_id as SourceCorrelationId,
                   created_at as CreatedAt, read_at as ReadAt
            from notifications
            where (
                (recipient_type = @UserType and recipient_key = @UserKey)
                or (recipient_type = @RoleType and recipient_key = any(@RoleKeys))
            )
            """ + (unreadOnly ? " and read_at is null " : string.Empty) + """
            order by created_at desc
            limit @Limit
            offset @Offset;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        var rows = await conn.QueryAsync<NotificationReadModel>(new CommandDefinition(
            sql,
            new
            {
                UserType = NotificationRecipientType.User,
                UserKey = userKey,
                RoleType = NotificationRecipientType.Role,
                RoleKeys = roleKeys,
                Limit = Math.Clamp(limit, 1, 200),
                Offset = Math.Max(0, offset)
            },
            cancellationToken: ct));

        return rows.ToArray();
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        var roleKeys = roles.Select(r => r.Trim().ToLowerInvariant()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToArray();
        var userKey = userId.ToString();

        const string sql = """
            select count(*)
            from notifications
            where read_at is null
              and (
                (recipient_type = @UserType and recipient_key = @UserKey)
                or (recipient_type = @RoleType and recipient_key = any(@RoleKeys))
              );
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        var count = await conn.ExecuteScalarAsync<long>(new CommandDefinition(
            sql,
            new
            {
                UserType = NotificationRecipientType.User,
                UserKey = userKey,
                RoleType = NotificationRecipientType.Role,
                RoleKeys = roleKeys
            },
            cancellationToken: ct));
        return (int)Math.Clamp(count, 0, int.MaxValue);
    }

    public async Task<bool> MarkReadAsync(Guid notificationId, Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        var roleKeys = roles.Select(r => r.Trim().ToLowerInvariant()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToArray();
        var userKey = userId.ToString();

        const string sql = """
            update notifications
            set read_at = coalesce(read_at, now() at time zone 'utc')
            where id = @Id
              and (
                (recipient_type = @UserType and recipient_key = @UserKey)
                or (recipient_type = @RoleType and recipient_key = any(@RoleKeys))
              );
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        var rows = await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                Id = notificationId,
                UserType = NotificationRecipientType.User,
                UserKey = userKey,
                RoleType = NotificationRecipientType.Role,
                RoleKeys = roleKeys
            },
            cancellationToken: ct));
        return rows > 0;
    }

    public async Task<int> MarkAllReadAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        var roleKeys = roles.Select(r => r.Trim().ToLowerInvariant()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToArray();
        var userKey = userId.ToString();

        const string sql = """
            update notifications
            set read_at = now() at time zone 'utc'
            where read_at is null
              and (
                (recipient_type = @UserType and recipient_key = @UserKey)
                or (recipient_type = @RoleType and recipient_key = any(@RoleKeys))
              );
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        return await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                UserType = NotificationRecipientType.User,
                UserKey = userKey,
                RoleType = NotificationRecipientType.Role,
                RoleKeys = roleKeys
            },
            cancellationToken: ct));
    }
}
