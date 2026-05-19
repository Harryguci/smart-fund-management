using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class SentimentShiftDetectedConsumer : IConsumer<SentimentShiftDetectedEvent>
{
    private readonly ILogger<SentimentShiftDetectedConsumer> _logger;
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public SentimentShiftDetectedConsumer(
        ILogger<SentimentShiftDetectedConsumer> logger,
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _logger = logger;
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<SentimentShiftDetectedEvent> context)
    {
        var msg = context.Message;
        var ticker = msg.Ticker ?? "unknown";
        var severity = msg.Severity ?? "medium";

        _logger.LogInformation(
            "Sentiment shift detected: Ticker={Ticker} ShiftType={ShiftType} Severity={Severity}",
            ticker,
            msg.ShiftType,
            severity);

        var subject = $"Sentiment shift: {ticker} ({severity})";
        var body = BuildAlertBody(msg);
        var detectedAt = ParseDetectedAt(msg.DetectedAt);
        var correlationId = $"{ticker}:{detectedAt:O}:{msg.ShiftType}";

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = subject,
                Body = body,
                Category = "Sentiment",
                Severity = severity,
                SourceEvent = msg.EventType ?? "sentiment.shift_detected",
                SourceCorrelationId = correlationId
            },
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
