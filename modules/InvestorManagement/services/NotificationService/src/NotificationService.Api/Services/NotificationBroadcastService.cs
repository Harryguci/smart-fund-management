using Microsoft.Extensions.Options;
using NotificationService.Api.Contracts;
using NotificationService.Api.Options;

namespace NotificationService.Api.Services;

public interface INotificationBroadcastService
{
    /// <summary>
    /// Validates and stores notifications. Returns number of logical recipients written (roles count or 1 for user).
    /// </summary>
    Task<NotificationBroadcastResponse> BroadcastAsync(
        NotificationBroadcastRequest request,
        string operatorSub,
        CancellationToken ct);
}

public sealed class NotificationBroadcastService : INotificationBroadcastService
{
    public const string NotificationsAdminPermission = "SmartFund.Notifications.Admin";
    public const string SourceEvent = "admin.broadcast";

    private readonly INotificationIngestionService _ingestion;
    private readonly BroadcastOptions _options;

    public NotificationBroadcastService(
        INotificationIngestionService ingestion,
        IOptions<BroadcastOptions> options)
    {
        _ingestion = ingestion;
        _options = options.Value;
    }

    public async Task<NotificationBroadcastResponse> BroadcastAsync(
        NotificationBroadcastRequest request,
        string operatorSub,
        CancellationToken ct)
    {
        var target = request.Target.Trim().ToLowerInvariant();
        var title = request.Title.Trim();
        var body = request.Body.Trim();
        var category = request.Category.Trim();
        var severity = request.Severity.Trim();

        if (title.Length == 0 || title.Length > 200)
        {
            throw new BroadcastValidationException("Title is required and must be at most 200 characters.");
        }

        if (body.Length == 0 || body.Length > 8000)
        {
            throw new BroadcastValidationException("Body is required and must be at most 8000 characters.");
        }

        if (category.Length == 0 || category.Length > 64)
        {
            throw new BroadcastValidationException("Category must be 1–64 characters.");
        }

        if (severity.Length == 0 || severity.Length > 32)
        {
            throw new BroadcastValidationException("Severity must be 1–32 characters.");
        }

        var correlationId = $"{operatorSub}:{Guid.NewGuid():N}";
        var createdAt = DateTimeOffset.UtcNow;

        switch (target)
        {
            case "all":
            {
                var roles = _options.AllUserRoles?
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray() ?? [];

                if (roles.Length == 0)
                {
                    throw new BroadcastValidationException(
                        "Broadcast:AllUserRoles is empty. Configure at least one role for target \"all\".");
                }

                await _ingestion.StoreForRolesAsync(
                    roles,
                    title,
                    body,
                    category,
                    severity,
                    SourceEvent,
                    correlationId,
                    createdAt,
                    ct);

                return new NotificationBroadcastResponse(roles.Length);
            }

            case "roles":
            {
                var names = request.RoleNames?
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray() ?? [];

                if (names.Length == 0)
                {
                    throw new BroadcastValidationException("roleNames must contain at least one role for target \"roles\".");
                }

                await _ingestion.StoreForRolesAsync(
                    names,
                    title,
                    body,
                    category,
                    severity,
                    SourceEvent,
                    correlationId,
                    createdAt,
                    ct);

                return new NotificationBroadcastResponse(names.Length);
            }

            case "user":
            {
                if (request.UserId is not { } userId || userId == Guid.Empty)
                {
                    throw new BroadcastValidationException("userId is required for target \"user\".");
                }

                await _ingestion.StoreForUserAsync(
                    userId,
                    title,
                    body,
                    category,
                    severity,
                    SourceEvent,
                    correlationId,
                    createdAt,
                    ct);

                return new NotificationBroadcastResponse(1);
            }

            default:
                throw new BroadcastValidationException("target must be \"all\", \"roles\", or \"user\".");
        }
    }
}

public sealed class BroadcastValidationException : Exception
{
    public BroadcastValidationException(string message) : base(message)
    {
    }
}
