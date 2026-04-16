using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Services;

public interface INotificationIngestionService
{
    Task StoreAsync(NotificationCreateModel model, CancellationToken ct);
    Task StoreForUserAsync(Guid userId, string title, string body, string category, string severity, string sourceEvent, string sourceCorrelationId, DateTimeOffset createdAt, CancellationToken ct);
    Task StoreForRolesAsync(IEnumerable<string> roles, string title, string body, string category, string severity, string sourceEvent, string sourceCorrelationId, DateTimeOffset createdAt, CancellationToken ct);
}

public sealed class NotificationIngestionService : INotificationIngestionService
{
    private readonly INotificationRepository _repository;

    public NotificationIngestionService(INotificationRepository repository)
    {
        _repository = repository;
    }

    public Task StoreForUserAsync(
        Guid userId,
        string title,
        string body,
        string category,
        string severity,
        string sourceEvent,
        string sourceCorrelationId,
        DateTimeOffset createdAt,
        CancellationToken ct)
    {
        return StoreAsync(new NotificationCreateModel
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = userId.ToString(),
            Channel = NotificationChannel.InApp,
            Title = title,
            Body = body,
            Category = category,
            Severity = severity,
            SourceEvent = sourceEvent,
            SourceCorrelationId = sourceCorrelationId,
            CreatedAt = createdAt
        }, ct);
    }

    public async Task StoreForRolesAsync(
        IEnumerable<string> roles,
        string title,
        string body,
        string category,
        string severity,
        string sourceEvent,
        string sourceCorrelationId,
        DateTimeOffset createdAt,
        CancellationToken ct)
    {
        foreach (var role in roles
                     .Where(r => !string.IsNullOrWhiteSpace(r))
                     .Select(r => r.Trim().ToLowerInvariant())
                     .Distinct())
        {
            await StoreAsync(new NotificationCreateModel
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channel = NotificationChannel.InApp,
                Title = title,
                Body = body,
                Category = category,
                Severity = severity,
                SourceEvent = sourceEvent,
                SourceCorrelationId = sourceCorrelationId,
                CreatedAt = createdAt
            }, ct);
        }
    }

    public Task StoreAsync(NotificationCreateModel model, CancellationToken ct) =>
        _repository.UpsertAsync(model, ct);
}
