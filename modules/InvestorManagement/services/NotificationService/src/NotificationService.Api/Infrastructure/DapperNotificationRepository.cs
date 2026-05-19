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
            with inserted as (
                insert into notifications (
                    id, recipient_type, recipient_key, channel, title, body, category, severity,
                    source_event, source_correlation_id, template_key, variables_json, created_at, read_at
                )
                values (
                    @Id, @RecipientType, @RecipientKey, @Channel, @Title, @Body, @Category, @Severity,
                    @SourceEvent, @SourceCorrelationId, @TemplateKey, cast(@VariablesJson as jsonb), @CreatedAt, null
                )
                on conflict (source_event, source_correlation_id, recipient_type, recipient_key, channel)
                do nothing
                returning id
            )
            insert into notification_deliveries (
                id, notification_id, channel, status, attempt_count, next_attempt_at, updated_at
            )
            select gen_random_uuid(), inserted.id, @Channel, @PendingStatus, 0, @CreatedAt, @CreatedAt
            from inserted
            where @Channel <> @InAppChannel;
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
                model.Channel,
                model.Title,
                model.Body,
                model.Category,
                model.Severity,
                model.SourceEvent,
                model.SourceCorrelationId,
                model.TemplateKey,
                model.VariablesJson,
                model.CreatedAt,
                PendingStatus = NotificationDeliveryStatus.Pending,
                InAppChannel = NotificationChannel.InApp
            },
            cancellationToken: ct));
    }

    public async Task<IReadOnlyList<PendingDeliveryModel>> GetPendingDeliveriesAsync(int take, CancellationToken ct)
    {
        const string sql = """
            select d.id as DeliveryId,
                   d.notification_id as NotificationId,
                   d.channel as Channel,
                   n.recipient_type as RecipientType,
                   n.recipient_key as RecipientKey,
                   n.title as Title,
                   n.body as Body,
                   n.category as Category,
                   n.severity as Severity,
                   d.attempt_count as AttemptCount
            from notification_deliveries d
            inner join notifications n on n.id = d.notification_id
            where d.status in (@PendingStatus, @RetryStatus)
              and d.next_attempt_at <= now() at time zone 'utc'
            order by d.next_attempt_at asc
            limit @Take;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        var rows = await conn.QueryAsync<PendingDeliveryModel>(new CommandDefinition(
            sql,
            new
            {
                PendingStatus = NotificationDeliveryStatus.Pending,
                RetryStatus = NotificationDeliveryStatus.RetryScheduled,
                Take = Math.Clamp(take, 1, 200)
            },
            cancellationToken: ct));
        return rows.ToArray();
    }

    public async Task MarkDeliveryProcessingAsync(Guid deliveryId, CancellationToken ct)
    {
        const string sql = """
            update notification_deliveries
            set status = @Status,
                updated_at = now() at time zone 'utc'
            where id = @Id;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new { Id = deliveryId, Status = NotificationDeliveryStatus.Processing },
            cancellationToken: ct));
    }

    public async Task MarkDeliverySentAsync(Guid deliveryId, string providerMessageId, CancellationToken ct)
    {
        const string sql = """
            update notification_deliveries
            set status = @Status,
                provider_message_id = @ProviderMessageId,
                last_error = null,
                updated_at = now() at time zone 'utc'
            where id = @Id;

            insert into notification_delivery_logs (id, delivery_id, event_name, metadata_json, created_at)
            values (gen_random_uuid(), @Id, 'sent', cast(@MetadataJson as jsonb), now() at time zone 'utc');
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                Id = deliveryId,
                Status = NotificationDeliveryStatus.Sent,
                ProviderMessageId = providerMessageId,
                MetadataJson = $"{{\"providerMessageId\":\"{providerMessageId}\"}}"
            },
            cancellationToken: ct));
    }

    public async Task MarkDeliveryFailureAsync(Guid deliveryId, string status, string reason, DateTimeOffset? nextAttemptAt, CancellationToken ct)
    {
        const string sql = """
            update notification_deliveries
            set status = @Status,
                last_error = @Reason,
                attempt_count = attempt_count + 1,
                next_attempt_at = @NextAttemptAt,
                updated_at = now() at time zone 'utc'
            where id = @Id;

            insert into notification_delivery_logs (id, delivery_id, event_name, metadata_json, created_at)
            values (gen_random_uuid(), @Id, 'failed', cast(@MetadataJson as jsonb), now() at time zone 'utc');
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await conn.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                Id = deliveryId,
                Status = status,
                Reason = reason,
                NextAttemptAt = nextAttemptAt,
                MetadataJson = $"{{\"reason\":\"{reason.Replace("\"", "'")}\"}}"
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

        var unreadClause = unreadOnly ? " and read_at is null " : " ";

        var sql = """
            select id, recipient_type as RecipientType, recipient_key as RecipientKey, channel as Channel, title, body, category,
                   severity, source_event as SourceEvent, source_correlation_id as SourceCorrelationId,
                   variables_json::text as VariablesJson,
                   created_at as CreatedAt, read_at as ReadAt
            from notifications
            where (
                (recipient_type = @UserType and recipient_key = @UserKey)
                or (recipient_type = @RoleType and recipient_key = any(@RoleKeys))
            )
              and channel = @Channel
            """ + unreadClause + """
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
                Channel = NotificationChannel.InApp,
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
              )
              and channel = @Channel;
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
                RoleKeys = roleKeys,
                Channel = NotificationChannel.InApp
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
              )
              and channel = @Channel;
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
                RoleKeys = roleKeys,
                Channel = NotificationChannel.InApp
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
              )
              and channel = @Channel;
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
                RoleKeys = roleKeys,
                Channel = NotificationChannel.InApp
            },
            cancellationToken: ct));
    }

}
