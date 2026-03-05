using MassTransit;
using Microsoft.Extensions.Logging;
using NotificationService.Api.Contracts;

namespace NotificationService.Api.Consumers;

/// <summary>
/// Consumes sentiment.shift_detected events from the SFMS.AIIntelligence exchange.
/// Logs the alert and queues it for future email/SMS/push to finance admins.
/// </summary>
public sealed class SentimentShiftDetectedConsumer : IConsumer<SentimentShiftDetectedEvent>
{
    private readonly ILogger<SentimentShiftDetectedConsumer> _logger;

    public SentimentShiftDetectedConsumer(ILogger<SentimentShiftDetectedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<SentimentShiftDetectedEvent> context)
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
            "TODO: resolve recipients from IdentityService, send via email/SMS based on preferences.",
            subject);

        // TODO: enqueue to notification channel (email/SMS/push) once sending is implemented.
        // Recipients: finance admins (FinanceSpecialist, Backoffice, Admin roles).
        // Template: use subject/body above or load from template store.
        return Task.CompletedTask;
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
}
