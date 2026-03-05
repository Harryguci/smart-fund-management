using ComplianceService.Api.Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ComplianceService.Api.Consumers;

/// <summary>
/// Consumes sentiment.shift_detected events from the SFMS.AIIntelligence exchange.
/// Logs the event; can be extended to store or use for breach-context enrichment.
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
        _logger.LogInformation(
            "Sentiment shift detected: Ticker={Ticker}, ShiftType={ShiftType}, Magnitude={Magnitude}, " +
            "Current={CurrentSentiment}, Previous={PreviousSentiment}, Severity={Severity}, DetectedAt={DetectedAt}",
            msg.Ticker,
            msg.ShiftType,
            msg.Magnitude,
            msg.CurrentSentiment,
            msg.PreviousSentiment,
            msg.Severity,
            msg.DetectedAt);
        return Task.CompletedTask;
    }
}
