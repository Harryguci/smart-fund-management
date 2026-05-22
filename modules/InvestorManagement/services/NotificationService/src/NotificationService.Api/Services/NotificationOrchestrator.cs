using System.Text.Json;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Services;

public interface INotificationOrchestrator
{
    Task<SendNotificationResponse> EnqueueAsync(SendNotificationCommand command, CancellationToken ct);
    Task<SendNotificationResponse> EnqueueOtpDeliveryAsync(SendOtpDeliveryCommand command, CancellationToken ct);
}

public sealed class NotificationOrchestrator : INotificationOrchestrator
{
    private readonly INotificationIngestionService _ingestion;
    private readonly ITemplateRenderService _templates;
    private readonly INotificationPreferenceService _preferences;
    private readonly INotificationRateLimitService _rateLimiter;

    public NotificationOrchestrator(
        INotificationIngestionService ingestion,
        ITemplateRenderService templates,
        INotificationPreferenceService preferences,
        INotificationRateLimitService rateLimiter)
    {
        _ingestion = ingestion;
        _templates = templates;
        _preferences = preferences;
        _rateLimiter = rateLimiter;
    }

    public async Task<SendNotificationResponse> EnqueueAsync(SendNotificationCommand command, CancellationToken ct)
    {
        Validate(command.RecipientType, command.RecipientKey);
        var channels = NormalizeChannels(command.Channels);
        var rendered = _templates.Render(command.TemplateKey, command.Title, command.Body, command.Variables);
        var written = 0;
        foreach (var channel in channels)
        {
            if (!await _preferences.IsEnabledAsync(command.RecipientType, command.RecipientKey, channel, command.Category, ct))
            {
                continue;
            }

            if (!await _rateLimiter.AllowAsync(command.RecipientType, command.RecipientKey, channel, ct))
            {
                continue;
            }

            var recipientKey = NormalizeRecipientKey(command.RecipientType, command.RecipientKey);
            var model = new NotificationCreateModel
            {
                RecipientType = command.RecipientType,
                RecipientKey = recipientKey,
                Channel = channel,
                Title = rendered.Title,
                Body = rendered.Body,
                Category = command.Category,
                Severity = command.Severity,
                SourceEvent = command.SourceEvent,
                SourceCorrelationId = command.SourceCorrelationId,
                TemplateKey = command.TemplateKey,
                VariablesJson = command.Variables is null ? null : JsonSerializer.Serialize(command.Variables)
            };
            await _ingestion.StoreAsync(model, ct);
            written++;
        }

        return new SendNotificationResponse(Guid.NewGuid(), written);
    }

    public Task<SendNotificationResponse> EnqueueOtpDeliveryAsync(SendOtpDeliveryCommand command, CancellationToken ct)
    {
        var body = $"{command.Message} Ref:{command.OtpReference}";
        return EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = command.RecipientType,
            RecipientKey = command.RecipientKey,
            Channels = [command.Channel],
            Title = "OTP verification",
            Body = body,
            Category = "Security",
            Severity = "info",
            SourceEvent = "identity.otp.send.requested",
            SourceCorrelationId = command.CorrelationId
        }, ct);
    }

    private static string[] NormalizeChannels(IEnumerable<string> channels) =>
        channels.Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToLowerInvariant())
            .Distinct()
            .ToArray();

    private static string NormalizeRecipientKey(string recipientType, string recipientKey)
    {
        var trimmed = recipientKey.Trim();
        return recipientType.Equals(NotificationRecipientType.Role, StringComparison.OrdinalIgnoreCase)
            ? trimmed.ToLowerInvariant()
            : trimmed;
    }

    private static void Validate(string recipientType, string recipientKey)
    {
        if (string.IsNullOrWhiteSpace(recipientType))
        {
            throw new ArgumentException("recipientType is required.");
        }
        if (string.IsNullOrWhiteSpace(recipientKey))
        {
            throw new ArgumentException("recipientKey is required.");
        }
    }
}
