using MassTransit;
using Microsoft.Extensions.Logging;
using NotificationService.Api.Contracts;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

/// <summary>
/// Consumes sentiment.shift_detected events from the SFMS.AIIntelligence exchange.
/// Logs the alert and queues it for future email/SMS/push to finance admins.
/// </summary>
public sealed class SentimentShiftDetectedConsumer : IConsumer<SentimentShiftDetectedEvent>
{
    private readonly ILogger<SentimentShiftDetectedConsumer> _logger;
    private readonly INotificationIngestionService _ingestion;
    private static readonly string[] FinanceRoles = ["FinanceSpecialist", "Backoffice", "Admin"];

    public SentimentShiftDetectedConsumer(
        ILogger<SentimentShiftDetectedConsumer> logger,
        INotificationIngestionService ingestion)
    {
        _logger = logger;
        _ingestion = ingestion;
    }

    public async Task Consume(ConsumeContext<SentimentShiftDetectedEvent> context)
    {
        var msg = context.Message;
        var ticker = msg.Ticker ?? "unknown";
        var severity = msg.Severity ?? "medium";

        _logger.LogInformation(
            "Sentiment shift detected: Ticker={Ticker} ShiftType={ShiftType} Magnitude={Magnitude} " +
            "Current={CurrentSentiment} Previous={PreviousSentiment} Severity={Severity} DetectedAt={DetectedAt}",
            ticker,
            msg.ShiftType,
            msg.Magnitude,
            msg.CurrentSentiment,
            msg.PreviousSentiment,
            severity,
            msg.DetectedAt);

        var subject = $"Sentiment shift: {ticker} ({severity})";
        var body = BuildAlertBody(msg);

        _logger.LogInformation(
            "Sentiment alert prepared for finance admins: Subject={Subject}. " +
            "Persisting as in-app notification.",
            subject);

        var detectedAt = ParseDetectedAt(msg.DetectedAt);
        var correlationId = $"{ticker}:{detectedAt:O}:{msg.ShiftType}";

        await _ingestion.StoreForRolesAsync(
            FinanceRoles,
            title: subject,
            body: body,
            category: "Sentiment",
            severity: severity,
            sourceEvent: msg.EventType ?? "sentiment.shift_detected",
            sourceCorrelationId: correlationId,
            createdAt: detectedAt,
            context.CancellationToken);
    }

    private static string BuildAlertBody(SentimentShiftDetectedEvent msg)
    {
        return $@"Market sentiment shift detected for {msg.Ticker}.

Shift: {msg.PreviousSentiment} → {msg.CurrentSentiment} ({msg.ShiftType})
Magnitude: {msg.Magnitude:F2}
Severity: {msg.Severity}
Detected at: {msg.DetectedAt}

Review the admin dashboard for details.";
    }

    private static DateTimeOffset ParseDetectedAt(string? detectedAt)
    {
        if (DateTimeOffset.TryParse(detectedAt, out var parsed))
        {
            return parsed;
        }

        return DateTimeOffset.UtcNow;
    }
}
